using System;
using SpaceDragon.Traversal;

internal static class Checks
{
    static void Require(bool ok, string name)
    {
        if (!ok) throw new InvalidOperationException(name);
    }

    public static void Run()
    {
        var layout = LukeArenaData.Create();
        Require(!layout.answerPresses && !layout.teamRing && !layout.watchOpenGround, "Switch defaults");
        var input = new ArenaInput {action=true,pounce=true,jump=true,power=true,sidekick=true};
        var held = ArenaSimulation.Create(layout);
        held.held = 1;
        Require(ArenaSimulation.Step(layout,held,input).experimentAnswers == 0, "Feedback default");
        layout.answerPresses = true;
        var result = ArenaSimulation.Step(layout,held,input);
        const ArenaAnswer all = ArenaAnswer.DadWave | ArenaAnswer.JumpSpark | ArenaAnswer.PowerSpark |
                                ArenaAnswer.PounceSpark | ArenaAnswer.ActionSpark;
        Require(result.experimentAnswers == all, "Simultaneous buttons");
        result = ArenaSimulation.Step(layout,result,input);
        Require(result.experimentAnswers == 0, "Holding cannot spam");
        result = ArenaSimulation.Step(layout,result,default);
        Require(ArenaSimulation.Step(layout,result,input).experimentAnswers == all, "Rearm on release");

        var session = new ArenaSession(layout);
        session.State.held = 1;
        session.State.experimentTeam = true;
        session.Advance(.04,0,0,true,true,true,true,0,0,true);
        Require(session.FrameAnswers == all && !session.ShouldSave, "Short press across substeps");
        session.Settle();
        Require(session.FrameAnswers == 0 && session.State.experimentTeam, "Pause preserves teamwork");
        Require(session.Restore(session.SaveText(null)) == ArenaSaveStatus.Restored &&
                !session.State.experimentTeam, "No trial flags in the save");
    }
}
