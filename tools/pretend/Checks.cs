using System;
using SpaceDragon.Traversal;

internal static class Checks
{
    static void Require(bool ok, string name)
    {
        if (!ok) throw new InvalidOperationException(name);
    }

    // Catch on the same tick as takeoff. The freeze keeps the pose, but a tap
    // during it needs its own answer even when a previous jump is still latched.
    static ArenaSession CheckFloodlight(bool feedback)
    {
        var layout = LukeArenaData.Create();
        layout.answerPresses = feedback;
        var session = new ArenaSession(layout);
        session.State.hero = HeroSimulation.Create(layout.world,14.4,-5.6,0);
        void Tick(bool jump = false) =>
            session.Advance(TraversalTuning.Step,0,0,jump,false,false,false,0,0);
        Tick();
        Require(session.State.trial == TrialId.Stealth, "Enter yard");
        session.State.FindRobot("yard-floodlight").mode = RobotMode.Alert;
        session.PressJump();
        Tick(true);
        var caught = session.State;
        Require((session.FrameEvents & ArenaEvent.Caught) != 0 &&
                (session.FrameHeroEvents & HeroEvent.Jump) != 0 &&
                session.FrameAnswers == 0, "Takeoff and catch both count once");
        var before = session.SaveText(null);
        Tick();
        if (feedback) Require(session.FrameHeroEvents == 0, "Frozen pose repeated takeoff");
        Require((caught.hero.events & HeroEvent.Jump) != 0, "Previous tick stays intact");
        var expected = feedback ? ArenaAnswer.JumpSpark : ArenaAnswer.None;
        var direct = ArenaSimulation.Step(layout,session.State,new ArenaInput {jump=true});
        Require(direct.experimentAnswers == expected, "Fresh jump after takeoff during catch");
        session.PressJump();
        session.Advance(0,0,0,false,false,false,false,0,0);
        Require(session.FrameAnswers == 0, "Wait for a simulation step");
        Tick(true);
        Require(session.FrameAnswers == expected && !session.ShouldSave, "Latched re-press while frozen");
        Tick(true);
        Require(session.FrameAnswers == 0 && session.State.held > 0 &&
                session.SaveText(null) == before, "Holding cannot repeat or change progress");
        var taps = new ArenaSession(layout);
        taps.State.held = 1;
        for (int i=0; i<2; i++)
        {
            taps.PressJump();
            taps.Advance(TraversalTuning.Step,0,0,false,false,false,false,0,0);
            Require(taps.FrameAnswers == expected, "Two separate short taps while frozen");
        }
        return session;
    }

    static void CheckRecovery()
    {
        var original = CheckFloodlight(false);
        var session = CheckFloodlight(true);
        var before = session.SaveText(null);
        bool released = false;
        for (int i = 0; i < 240; i++)
        {
            original.Advance(TraversalTuning.Step,0,0,false,false,false,false,0,0);
            session.Advance(TraversalTuning.Step,0,0,false,false,false,false,0,0);
            var a = original.State.hero;
            var b = session.State.hero;
            released |= (session.FrameEvents & ArenaEvent.Release) != 0;
            Require(a.x == b.x && a.y == b.y && a.z == b.z && a.mode == b.mode &&
                    original.FrameEvents == session.FrameEvents &&
                    original.TotalStars == session.TotalStars, "Feedback changed recovery");
        }
        Require(released && session.SaveText(null) == original.SaveText(null), "Release and save parity");
        session.State.held = 1;
        session.PressJump();
        session.Settle();
        session.Advance(TraversalTuning.Step,0,0,false,false,false,false,0,0);
        Require(session.FrameAnswers == 0, "Pause drops pending feedback");
        session.PressJump();
        session.Restore(before);
        session.Advance(TraversalTuning.Step,0,0,false,false,false,false,0,0);
        Require(session.FrameAnswers == 0, "Restore drops pending feedback");
    }

    public static void Run()
    {
        CheckRecovery();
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
