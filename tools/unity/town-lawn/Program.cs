// Offline material bake for the Town Drive lawns. No vendor inputs.
// dotnet run -c Release --project tools/unity/town-lawn -- path/to/TownDriveTurf.bytes
// Requires ffmpeg on PATH. Stored values are sRGB albedo and linear tangent normals.
using System.Diagnostics;
using System.Globalization;
using System.Numerics;
using static System.MathF;

if (args.Length != 1 || File.Exists(args[0]))
    throw new ArgumentException("Supply a new output filename.");

// A twelve-metre tile. Generate past each border and wrap at the texel,
// including the normal derivative. A short leaf is about ten texels long.
const int N = 3072, Half = N / 2;
const float Metres = 12;
var random = new Random(19530);
var noise = new float[256 * 256];
var colour = new Vector3[N * N];
var relief = new float[N * N];
var growth = new float[N * N];
var moisture = new float[N * N];
var nap = new float[N * N];
for (int i = 0; i < noise.Length; i++) noise[i] = random.NextSingle() - .5f;
float Pick(float lo, float hi) => lo + random.NextSingle() * (hi - lo);
static float Ease(float v) => v * v * (3 - 2 * v);
static float Mix(float a, float b, float weight) => a + (b - a) * weight;
static int Index(int x, int y) => ((y + N) % N) * N + (x + N) % N;

float Field(float u, float v, int frequency, int salt)
{
    float x = u * frequency, y = v * frequency;
    int a = (int)Floor(x), b = (int)Floor(y);
    float h = Ease(x - a), k = Ease(y - b);
    float At(int i, int j) => noise[(salt + ((j % frequency) << 8) + i % frequency) & 65535];
    return Mix(Mix(At(a,b),At(a+1,b),h), Mix(At(a,b+1),At(a+1,b+1),h),k);
}

// Root layer, irrigation gradients, thatch and the direction of the cut.
// Integer wave counts across the full tile prevent a seam in the nap.
for (int y = 0; y < N; y++)
for (int x = 0; x < N; x++)
{
    int i = y*N+x;
    float u = x/(float)N, v = y/(float)N;
    float patch = .67f*Field(u,v,4,33)+.45f*Field(u,v,9,2113)+.31f*Field(u,v,21,6102)
        +.20f*Field(u,v,56,560)+.15f*Field(u,v,137,10341);
    float dry = Math.Clamp(.31f + patch*.99f + .19f*Field(u,v,64,543), 0, 1);
    float cut = Sin((6*u+3*v)*Tau+.65f*Field(u,v,6,114));
    moisture[i] = 1-dry;
    nap[i] = cut;
    float light = 1 + .25f*Field(u,v,7,928) + .23f*Field(u,v,19,1708) +
        .17f*Field(u,v,54,1388) + .15f*Field(u,v,156,2720) + cut*.054f;
    growth[i] = light;
    colour[i] = Vector3.Lerp(new Vector3(47,76,27),new Vector3(100,87,44),dry)
        * light * Pick(.71f,1.12f);
    relief[i] = Pick(.05f,.35f);
}

// Layer broad bent blades over darker runners. Short, brighter tips catch
// the eye at foot height. Leave lighting and contact shadows to the game.
for (int i = 0; i < 365000; i++)
{
    float x = Pick(0,N), y = Pick(0,N);
    int centre = Index((int)x,(int)y);
    float dry = 1-moisture[centre];
    float hue = Math.Clamp(dry+Pick(-.15f,.12f),0,1);
    var leaf = Vector3.Lerp(new Vector3(76,116,52),new Vector3(149,144,77),hue);
    float heading = Pick(0,Tau);
    for (int blade = 0; blade < 4; blade++)
    {
        float angle = heading + blade*2.4f + Pick(-.4f,.4f);
        float dx = Cos(angle) + .38f*nap[centre], dy = Sin(angle);
        float reach = Pick(5,16) * (1.1f-.35f*dry), bend = Pick(-3,3);
        float width = Pick(.66f,1.37f);
        float shine = Pick(.74f,1.35f)*growth[centre];
        Vector3 paint = random.NextSingle() < .014f + dry*dry*.14f ? new Vector3(170,143,85) : leaf;
        float lift = Pick(.4f,.96f);
        int steps = (int)Ceiling(reach * 1.28f);
        for (int s = 0; s <= steps; ++s)
        {
            float t = s/(float)steps;
            float r = reach*t, turn = bend*t*t;
            float px = x + r*dx-turn*dy, py = y + r*dy+turn*dx;
            float radius = width*(.86f+.22f*Sin(t*PI)-.6f*t*t*t*t);
            Vector3 ink = paint * (shine * (.57f+.64f*t));
            for (int oy=-1;oy<=1;oy++)
            for (int ox=-1;ox<=1;ox++)
            {
                int ix=(int)Round(px)+ox, iy=(int)Round(py)+oy;
                float w = Math.Clamp(radius+.42f-Sqrt((ix-px)*(ix-px)+(iy-py)*(iy-py)),0,1);
                if (w<=0) continue;
                int at = Index(ix,iy);
                colour[at] = Vector3.Lerp(colour[at],ink,w*.88f);
                relief[at] = Mix(relief[at], lift*(.48f+.52f*t),w);
            }
        }
    }
}

// Distant mip levels should resolve to a continuous sward. Separate the
// broad background from the blade strokes with a wrapped tent filter, then
// retain a quarter of the background contrast. Keep the original relief.
static void Blur(Vector3[] source, Vector3[] target)
{
    const int radius = 25;
    // Transpose as we write so both passes can read contiguous rows.
    for (int y = 0; y < N; y++)
    {
        int row = y*N;
        Vector3 sum = Vector3.Zero;
        for (int k = -radius; k <= radius; ++k)
            sum += source[row+(k+N)%N];
        for (int x = 0; x < N; ++x)
        {
            target[x*N+y] = sum / (2*radius+1);
            sum += source[row+(x+radius+1)%N] - source[row+(x-radius+N)%N];
        }
    }
}
var background = new Vector3[N*N];
var scratch = new Vector3[N*N];
Blur(colour, scratch);
Blur(scratch, background);
Blur(background, scratch);
Blur(scratch, background);
var sward = new Vector3(86,110,54);

static byte Quantize(float value) => (byte)Math.Clamp(Round(value),0,255);
var albedo = new byte[N*N*3];
var normal = new byte[Half*Half*3];
for (int i = 0; i < colour.Length; i++)
{
    colour[i] += .76f * (sward - background[i]);
    albedo[3*i] = Quantize(colour[i].X);
    albedo[3*i+1] = Quantize(colour[i].Y);
    albedo[3*i+2] = Quantize(colour[i].Z);
}
float Height(int x, int y) => (relief[Index(x,y)] + relief[Index(x+1,y)] +
    relief[Index(x,y+1)] + relief[Index(x+1,y+1)]) * .25f;
for (int y = 0; y < N; y+=2)
for (int x = 0; x < N; x+=2)
{
    int at = ((y/2)*Half + x/2)*3;
    var n = Vector3.Normalize(new Vector3(Height(x-2,y)-Height(x+2,y),
        Height(x,y+2)-Height(x,y-2),.55f));
    normal[at] = Quantize(127.5f+127.5f*n.X);
    normal[at+1] = Quantize(127.5f+127.5f*n.Y);
    normal[at+2] = Quantize(127.5f+127.5f*n.Z);
}

static byte[] Compress(byte[] rgb, int size, bool linear)
{
    string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".jpg");
    try
    {
        string format = linear ? "-q:v 5 -pix_fmt yuvj444p" : "-q:v 4 -pix_fmt yuvj444p";
        using var process = Process.Start(new ProcessStartInfo("ffmpeg",
            $"-v error -n -f rawvideo -pix_fmt rgb24 -s {size}x{size} -i pipe:0 -frames:v 1 -threads 2 {format} \"{path}\"")
            { UseShellExecute=false, RedirectStandardInput=true, CreateNoWindow=true })!;
        using (var file = process.StandardInput.BaseStream) file.Write(rgb);
        process.WaitForExit();
        if (process.ExitCode != 0) throw new IOException("Texture encoding failed");
        return File.ReadAllBytes(path);
    }
    finally { File.Delete(path); }
}

var maps = new[]{ Compress(albedo,N,false), Compress(normal,Half,true) };
using var file = new BinaryWriter(new FileStream(args[0],FileMode.CreateNew));
file.Write("SDT1"u8);
file.Write(Metres);
foreach (var map in maps)
{
    file.Write(map.Length);
    file.Write(map);
    Console.WriteLine(map.Length.ToString(CultureInfo.InvariantCulture)+" bytes");
}
