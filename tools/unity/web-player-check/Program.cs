// Compile the WebGL player one assembly at a time. Combining the sources or adding
// Editor/test DLLs to the player would hide the very errors this check is for.
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System.Text.Json;

const string assets = "unity/SpaceDragon/Assets";
const string tools = "tools/unity/";
const string input = "dogfight-compile/Stubs/InputSystemStubs.cs";
const string rendering = "playground-compile/Stubs/RenderPipelineStubs.cs";
const string features = "playground-compile/Stubs/RenderFeatureStubs.cs";
const string story = "SpaceDragon.Story";
const string contact = "SpaceDragon.FirstContact";
const string tests = "SpaceDragon.Dogfight.Tests";
var output = AppContext.BaseDirectory;
var failures = 0;
void Error(string message) { Console.Error.WriteLine(message); failures++; }

var modules = JsonDocument.Parse(File.ReadAllText("unity/SpaceDragon/Packages/manifest.json"))
    .RootElement.GetProperty("dependencies");
var engine = Directory.GetFiles(Path.Combine(output, "engine"), "*.dll")
    .Where(p => !p.EndsWith("ScreenCaptureModule.dll") || modules.TryGetProperty("com.unity.modules.screencapture", out _));
var common = Directory.GetFiles(Path.Combine(output, "framework"), "*.dll").Concat(engine)
    .Select(p => MetadataReference.CreateFromFile(p)).ToList();

var byFolder = Directory.GetFiles(assets, "*.asmdef", SearchOption.AllDirectories)
    .ToDictionary(Path.GetDirectoryName, path => JsonSerializer.Deserialize<Assembly>(File.ReadAllText(path)));
var definitions = byFolder.Values.ToDictionary(a => a.name);
definitions.Add("Assembly-CSharp", new Assembly { name = "Assembly-CSharp",
    references = definitions.Values.Where(a => a.autoReferenced).Select(a => a.name).ToArray() });
var files = definitions.Keys.ToDictionary(key => key, _ => new List<string>());
foreach (var path in Directory.GetFiles(assets, "*.cs", SearchOption.AllDirectories))
{
    var parent = Path.GetDirectoryName(path);
    while (parent != assets && !byFolder.ContainsKey(parent)) parent = Path.GetDirectoryName(parent);
    // Editor is special only outside an assembly definition.
    if (byFolder.TryGetValue(parent, out var owner)) files[owner.name].Add(path);
    else if (!path.Split(Path.DirectorySeparatorChar).Contains("Editor")) files["Assembly-CSharp"].Add(path);
}

var web = new[] { "UNITY_WEBGL", "UNITY_CLOUD_BUILD", "UNITY_6000_0_OR_NEWER", "ENABLE_IL2CPP", "ENABLE_INPUT_SYSTEM" };
var windows = new[] { "UNITY_STANDALONE_WIN", "UNITY_STANDALONE", "ENABLE_INPUT_SYSTEM" };
var all = new Dictionary<string, CSharpCompilation>();
CSharpCompilation Compile(string name, bool native = false)
{
    var id = (native ? "windows/" : "web/") + name;
    if (all.TryGetValue(id, out var cached)) return cached;
    var asm = definitions[name];
    var options = new CSharpParseOptions(LanguageVersion.CSharp9, preprocessorSymbols: native ? windows : web);
    var refs = new List<MetadataReference>(common);
    foreach (var dependency in asm.references.Where(dep => dep.StartsWith("SpaceDragon.")))
    {
        if (!definitions.TryGetValue(dependency, out var target)) { Error($"{name}: missing assembly {dependency}"); continue; }
        if (target.Enabled(native ? "WindowsStandalone64" : "WebGL", native ? windows : web))
            refs.Add(Compile(dependency, native).ToMetadataReference());
    }

    // Use the repo's existing API shapes only in the assemblies that declare them.
    var shapes = new List<string>();
    if (asm.references.Contains("Unity.InputSystem"))
        shapes.Add(name switch {
            "SpaceDragon.BuildStamp" => "buildstamp/compile/Stubs/InputSystemStubs.cs",
            "SpaceDragon.Playground" => "playground-compile/Stubs/InputSystemStubs.cs",
            contact or story => "contact-compile/InputShape.cs",
            _ => input
        });
    if (asm.references.Contains("Unity.RenderPipelines.Universal.Runtime"))
        shapes.AddRange(name == story ? new[] { "story-compile/EngineShape.cs" } : new[] { rendering, features });
    if (name is "SpaceDragon.LaunchLab" or "SpaceDragon.TownDrive.Runtime")
        shapes.Add("journey-compile/Stubs/JourneyStubs.cs");
    if (native && name == "SpaceDragon.Dogfight") shapes.Add("dogfight-compile/Stubs/FlightInputStubs.cs");
    if (name == story) shapes.Add("story-compile/StoryEngine.cs");
    IEnumerable<string> sources = files[name];
    if (name == story) sources = sources.Where(p => Path.GetFileName(p) != "StoryEngine.cs");
    if (name == tests)
    {
        // Test code must bind across the real friend boundary, never in the player.
        refs.Add(MetadataReference.CreateFromFile(Path.Combine(output, "nunit.framework.dll")));
        sources = new[] { sources.Single(p => Path.GetFileName(p) == "SmoothnessMeterTests.cs") };
    }
    var trees = sources.Concat(shapes.Select(s => tools + s))
        .Select(p => CSharpSyntaxTree.ParseText(File.ReadAllText(p), options, p)).ToList();
    if (!native && name != tests)
    {
        foreach (var tree in trees)
        foreach (var node in tree.GetRoot().DescendantNodes().OfType<IdentifierNameSyntax>())
            if (node.Identifier.ValueText is "GetCommandLineArgs" or "UnityEditor" or "UnityEditorInternal")
                Error($"{node.GetLocation().GetLineSpan()}: {node} is unavailable in the web player");
    }
    var result = CSharpCompilation.Create(name, trees, refs,
        new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
    foreach (var d in result.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error)) Error(d.ToString());
    return all[id] = result;
}

var players = definitions.Values.Where(a => a.Enabled("WebGL", web)).ToList();
if (!players.Contains(definitions[contact]) || !players.Contains(definitions[story]) ||
    !players.Contains(definitions["SpaceDragon.FrontDoor"]))
    Error("WebGL requires the title, First Contact and The Hum.");
if (!definitions[story].Enabled("WindowsStandalone64", windows) ||
    !definitions[story].Enabled("Editor", new[] { "UNITY_EDITOR", "UNITY_WEBGL" }))
    Error("The chapter must remain available to Windows players and the Editor.");
if (!definitions[story].references.Contains("Unity.RenderPipelines.Core.Runtime") ||
    !modules.TryGetProperty("com.unity.render-pipelines.universal", out _))
    Error("StoryLook requires SRP Core and the Universal Render Pipeline package.");
if (players.Contains(definitions["SpaceDragon.OfflineFilm"]) ||
    !definitions["SpaceDragon.OfflineFilm"].Enabled("WindowsStandalone64", windows))
    Error("Offline capture must be available on Windows and excluded from WebGL.");
foreach (var asm in players) Compile(asm.name);
Compile(tests);
Compile("SpaceDragon.FrontDoor", native: true);
Compile(contact, native: true);
Compile("SpaceDragon.TownDrive.Runtime", native: true);
Compile("SpaceDragon.Dogfight", native: true);
Console.WriteLine($"WebGL: {players.Count} player assemblies, {players.Sum(a => files[a.name].Count)} sources. " +
    $"Also checked Windows Front Door, First Contact, Story, Town Drive, Dogfight, offline capture and the Dogfight test boundary. {failures} errors.");
return failures == 0 ? 0 : 1;

sealed class Assembly
{
    public string name { get; init; }
    public string[] references { get; init; } = [];
    public bool autoReferenced { get; init; } = true;
    public string[] includePlatforms { get; init; } = [];
    public string[] excludePlatforms { get; init; } = [];
    public string[] defineConstraints { get; init; } = [];
    public bool Enabled(string platform, string[] defines) =>
        (includePlatforms.Length == 0 || includePlatforms.Contains(platform)) &&
        !excludePlatforms.Contains(platform) &&
        defineConstraints.All(line => line.Split("||", StringSplitOptions.TrimEntries)
            .Any(term => term.StartsWith('!') ? !defines.Contains(term[1..]) : defines.Contains(term)));
}
