using System;
using System.Globalization;

namespace SpaceDragon.FirstContact
{
    // A hosted playthrough belongs to the title's selected campaign. Standalone
    // previews and the film tools never read a family's campaign by accident.
    internal sealed class StoryOpening
    {
        public int StartBeat;
        public bool Rehearse, Capture, LessMotion;
        public Action<int> EnterBeat;
        public Action Pod, Scan, Map, Finish;
    }

    /// <summary>Chapter selection and save policy for a single launch.</summary>
    internal sealed class StorySession
    {
        public readonly bool Automatic, CanSave;
        private readonly bool useCheckpoint;
        private readonly int? chapter, beat;

        public StorySession(string[] args)
        {
            bool Has(string flag) => Array.IndexOf(args, flag) >= 0;
            int? Number(string flag)
            {
                int at = Array.IndexOf(args, flag);
                return at >= 0 && at + 1 < args.Length &&
                    int.TryParse(args[at + 1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int value)
                    ? value : (int?)null;
            }

            chapter = Number("-storyChapter");
            beat = Number("-storyBeat");
            // Film and snapshot runs advance without a live input loop.
            Automatic = Has("-storyAuto") || Has("-storyFilm") || Has("-storySnap");
            useCheckpoint = !Automatic && !Has("-storyChapter") && !Has("-storyBeat");
            // A real-time peek may start at the family's checkpoint, but never replaces it.
            CanSave = useCheckpoint && !Has("-storyPeek");
        }

        public int Chapter(int saved) => chapter ?? (useCheckpoint ? saved : 1);

        public int StartBeat(bool withTitle, int saved, int count, out bool jump)
        {
            jump = withTitle && beat >= 0 && beat < count;
            if (jump) return beat.Value;
            if (!withTitle || !useCheckpoint) return 0;
            return Math.Max(0, Math.Min(saved, count - 1));
        }
    }

    /// <summary>Keep the idle hint, but also help if a stick drifts or a child keeps tapping.</summary>
    internal struct StoryAssist
    {
        public float Idle { get; private set; }
        private float elapsed;
        private bool helping, helpedLastTarget;

        public bool Step(float seconds, bool active, float patience, float grace)
        {
            Idle = active ? 0 : Idle + seconds;
            elapsed += seconds;
            // Give control back after a find. A child who needed help on the last
            // target gets a shorter wait for it on the next one.
            float limit = helpedLastTarget ? grace : patience + grace;
            helping |= Idle >= patience || elapsed >= limit;
            return helping;
        }

        public void NextTarget()
        {
            // With no input, keep assisting through the rest of the scan.
            elapsed = 0;
            helpedLastTarget = helping;
            helping = false;
        }
    }
}
