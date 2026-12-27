using System;
using System.Text.Json;
using System.Security.Cryptography;
using SpaceDragon.Traversal;

// Digest every original field after every tick of the shipped inputs.
// Omit only the opt-in experiment bookkeeping, absent in the recording.
internal static class Replay
{
    public static string Digest()
    {
        var layout = LukeArenaData.Create();
        var options = new JsonSerializerOptions { IncludeFields = true };
        var resolver = new System.Text.Json.Serialization.Metadata.DefaultJsonTypeInfoResolver();
        resolver.Modifiers.Add(info => {
            if (info.Type != typeof(ArenaState)) return;
            for (int i = info.Properties.Count-1; i>=0; --i)
                if (info.Properties[i].Name.StartsWith("experiment", StringComparison.Ordinal))
                    info.Properties.RemoveAt(i);
        });
        options.TypeInfoResolver = resolver;
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        foreach (var probe in LukeArenaData.Probes)
        {
            var s = ArenaSimulation.Create(layout);
            s.hero = HeroSimulation.Create(layout.world,probe.startX,probe.startZ,probe.startYaw,probe.hasStartY ? probe.startY : (double?)null);
            foreach (var part in probe.segments)
            {
                var input = new ArenaInput {moveX=part.moveX,moveZ=part.moveZ,aimX=part.aimX,aimZ=part.aimZ,
                    action=part.action,pounce=part.pounce,sidekick=part.sidekick,jump=part.jump,power=part.power};
                for (int i=0;i<part.steps;i++)
                {
                    s=ArenaSimulation.Step(layout,s,input);
                    hash.AppendData(JsonSerializer.SerializeToUtf8Bytes(s,options));
                }
            }
        }
        return Convert.ToHexString(hash.GetHashAndReset());
    }
}
