using System;
using System.Linq;
using System.Threading.Tasks;
using SpaceDragon.Traversal;

internal static class Program
{
    const double Dt=TraversalTuning.Step;
    static readonly string[] Names={"Three","Five","Masher","Adult","Sneaker","Runner","Idle","Sharing"};
    const ArenaEvent Action=ArenaEvent.Snare|ArenaEvent.Pounce|ArenaEvent.Quiet|ArenaEvent.Dive;
    const ArenaEvent Dad=ArenaEvent.Toss|ArenaEvent.Stun|ArenaEvent.Dive;
    sealed class Run
    {
        public int presses, missed, stars;
        public bool caught, hid;
        public double time, longest;
    }
    static Run Play(ArenaLayout layout,int profile,int seed,bool yard,bool remove)
    {
        var mind=new Mind(profile,seed,yard,remove);
        var state=ArenaSimulation.Create(layout);
        state.hero=HeroSimulation.Create(layout.world,yard?14.4:0,yard?-5.6:0,0);
        state.sidekick.x=state.hero.x-1.7; state.sidekick.z=state.hero.z-1.4;
        var row=new Run();
        int quiet=0, gap=0;
        ArenaInput last=default;
        for(int tick=0;tick<300*120;tick++)
        {
            var input=mind.Next(layout,state,tick*Dt);
            var previous=state;
            state=ArenaSimulation.Step(layout,state,input);
            var e=state.events;
            var h=ArenaSimulation.StepHeroEvents(previous,state);
            var a=state.experimentAnswers;
            void Count(bool edge, bool success) {
                if(!edge) return;
                row.presses++;
                if(!success) row.missed++;
            }
            Count(input.action&&!last.action,(e&Action)!=0 || (a&ArenaAnswer.ActionSpark)!=0);
            Count(input.pounce&&!last.pounce,(e&(ArenaEvent.Pounce|ArenaEvent.Dive))!=0 || (a&ArenaAnswer.PounceSpark)!=0);
            Count(input.sidekick&&!last.sidekick,(e&Dad)!=0 || (a&ArenaAnswer.DadWave)!=0);
            Count(input.jump&&!last.jump,(h&(HeroEvent.Jump|HeroEvent.Hop))!=0 || (a&ArenaAnswer.JumpSpark)!=0);
            Count(input.power&&!last.power,(h&(HeroEvent.Attach|HeroEvent.Climb))!=0 || (a&ArenaAnswer.PowerSpark)!=0);
            last=input;
            quiet=e!=0 || h!=0 || a!=0 ? 0 : quiet+1;
            gap=Math.Max(gap,quiet);
            row.caught|=(e&ArenaEvent.Caught)!=0;
            row.hid|=yard && state.hideId!="" && state.hideId!=layout.hides[0].id;
            row.time=(tick+1)*Dt;
            row.stars=yard ? state.progress.stealthStars : state.progress.ringStars;
            if(row.stars>0) break;
        }
        row.longest=gap*Dt;
        return row;
    }

    static int Main(string[] args)
    {
        Checks.Run();
        int n=args.Length==0?32:int.Parse(args[0]);
        if(n<1 || n>1000) throw new ArgumentOutOfRangeException(nameof(n));
        var layouts=Enumerable.Range(0,4).Select(_=>LukeArenaData.Create()).ToArray();
        layouts[1].answerPresses=true;
        layouts[2].teamRing=true;
        layouts[3].watchOpenGround=true;
        // The pinned replay predates the AR-05 eased lunge, so it runs with that switch off.
        bool eased=ArenaSimulation.EaseLunge;
        ArenaSimulation.EaseLunge=false;
        string digest=Replay.Digest();
        ArenaSimulation.EaseLunge=eased && Environment.GetEnvironmentVariable("SD_ARENA_OLD_LUNGE")!="1";
        if (digest!="672E12DF28556557CCBAE607B603BE9283C5768B0EB54CD567654A66C1AF0F07")
            throw new Exception("Default replay diverged from d51f877 (.NET 8 Linux x64).");
        Console.WriteLine("level,player,setting,finished,median,three,presses,missed,quietMax,caught,hid,under120");
        foreach(bool yard in new[]{false,true})
        for(int p=0;p<Names.Length;p++)
        {
            // Reuse a paired control only where the ablation cannot change this policy.
            bool usesPiece = yard ? p==3 || p==4 || p==7 : p==0 || p==1 || p==3 || p==7;
            foreach(int mode in usesPiece ? new[]{0,1,yard?3:2,4,5} : new[]{0,1,yard?3:2})
            {
                int which=mode<4?mode:mode==4?0:yard?3:2;
                var runs=new Run[p==6?1:n]; // no input, no random choices
                Parallel.For(0,runs.Length,i=>runs[i]=Play(layouts[which],p,(yard?2000:1000)+i,yard,mode>=4));
                if(runs.Length==1) runs=Enumerable.Repeat(runs[0],n).ToArray();
                var wins=runs.Where(x=>x.stars>0).OrderBy(x=>x.time).ToArray();
                string median=wins.Length>0?wins[wins.Length/2].time.ToString("F2"):"-";
                Console.WriteLine($"{(yard?"yard":"ring")},{Names[p]},{mode},{wins.Length},{median},{wins.Count(x=>x.stars==3)},{runs.Sum(x=>x.presses)},{runs.Sum(x=>x.missed)},{runs.Max(x=>x.longest):F1},{runs.Count(x=>x.caught)},{runs.Count(x=>x.hid)},{wins.Count(x=>x.time<=120)}");
            }
        }
        return 0;
    }
}
