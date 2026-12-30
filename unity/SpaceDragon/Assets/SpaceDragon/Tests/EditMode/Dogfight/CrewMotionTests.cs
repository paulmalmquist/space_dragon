using NUnit.Framework;
using SpaceDragon.Family;
using UnityEngine;

namespace SpaceDragon.Dogfight.Tests
{
    public class CrewMotionTests
    {
        [Test]
        public void ReorderedRosterKeepsEachOperatorsStationAndActions()
        {
            var roster=(CrewPost[])CrewPost.Posts.Clone();
            System.Array.Reverse(roster);
            foreach (var post in roster)
            {
                var member=FamilyMember.ById[post.Id];
                Assert.That(post.Member,Is.SameAs(member));
                Assert.That(post.Standing,Is.EqualTo(post.Id=="maria"));
                Assert.That(post.Pilot,Is.EqualTo(post.Id=="paul"));
                Assert.That(post.Health,Is.EqualTo(post.Id=="luna" ? DragonSystem.Propulsion :
                    post.Id=="luke" ? DragonSystem.Weapons : DragonSystem.Hull));
                var key=CrewMotion.Hand(post,true,2.7f,1);
                if (post.Standing) Assert.That(key.Key.x,Is.EqualTo(-.21f).Within(.0001f));
                else Assert.That(Mathf.Abs(key.Key.x),Is.LessThan(.20f));
                for (int t=0;t<150;t++)
                    Assert.That(CrewMotion.Blink(t/20f,post,0),Is.EqualTo(FamilyMotion.Lid(member.Motion.BlinkAge(t/20f))));
            }
        }

        [Test]
        public void AHandCanRestWhileTheOtherWorksAndTheCrewPauseToRead()
        {
            foreach (var post in CrewPost.Posts)
            {
                int quiet=0, longest=0, both=0, soloLeft=0, soloRight=0;
                for (int i=0;i<24*60;++i)
                {
                    float t=i/60f;
                    var a=CrewMotion.Hand(post,true,t,0);
                    var b=CrewMotion.Hand(post,false,t,0);
                    bool IsResting(bool left,CrewStroke hand) =>
                        hand.Lift<.0001f && hand.Key==CrewMotion.Hand(post,left,t+.033f,0).Key;
                    bool l=IsResting(true,a), r=IsResting(false,b);
                    if (l && r) { ++quiet; ++both; } else quiet=0;
                    if (l && !r) ++soloRight;
                    if (r && !l) ++soloLeft;
                    if (quiet>longest) longest=quiet;
                }
                Assert.That(longest,Is.GreaterThan(60),post.Id);
                Assert.That(both, Is.InRange(450,1080),post.Id);
                Assert.That(soloLeft, Is.GreaterThan(120),post.Id);
                Assert.That(soloRight, Is.GreaterThan(120),post.Id);
            }
        }

        [TestCase(30)]
        [TestCase(60)]
        [TestCase(120)]
        [TestCase(240)]
        public void GloveTrajectoriesStayOnTheControlsAndCrossLoopSeamsSmoothly(int hz)
        {
            for (int i=0;i<CrewPost.Posts.Length;i++)
            for (int j=0;j<2;j++)
            {
                var post=CrewPost.Posts[i];
                float peak=0, excursion=0, min=1;
                Vector3 previous=Vector3.zero;
                for (int f=0;f<45*hz;f++)
                {
                    var s=CrewMotion.Hand(post,j==0,f/(float)hz,0);
                    excursion=Mathf.Max(excursion,s.Lift);
                    min=Mathf.Min(min,s.Lift);
                    Vector3 p=post.Touch(s.Key)+post.Normal*(post.Scale*s.Lift);
                    if (f>0) peak=Mathf.Max(peak,(p-previous).magnitude*hz);
                    if (s.Lift<-.00001f || Mathf.Abs(s.Key.x)>.234f || Mathf.Abs(s.Key.y)>.085f)
                        Assert.Fail("Outside the surface at "+post.Id+" frame "+f);
                    previous=p;
                }
                Assert.That(peak,Is.LessThan(.85f),post.Id);
                Assert.That(min,Is.EqualTo(0).Within(.00001f));
                Assert.That(excursion,Is.GreaterThan(.04f));
            }
        }

        [Test]
        public void EveryStationHasTimeToReadTheDisplayWithBothHandsDown()
        {
            foreach (var post in CrewPost.Posts)
            {
                int reading=0, longest=0;
                for (int i=0;i<60*40;i++)
                {
                    float time=i/60f;
                    var key=CrewMotion.Focus(post,time,out float read);
                    Assert.That(Mathf.Abs(key.x),Is.LessThan(.23f));
                    if (read>.85f)
                    {
                        Assert.That(CrewMotion.Hand(post,true,time,0).Lift,Is.Zero.Within(.0001f),post.Id);
                        Assert.That(CrewMotion.Hand(post,false,time,0).Lift,Is.Zero.Within(.0001f),post.Id);
                        ++reading;
                        if (reading>longest) longest=reading;
                    }
                    else reading=0;
                }
                Assert.That(longest,Is.GreaterThan(24),post.Id);
            }
        }

        [Test]
        public void MariaTouchesTheFlatLensInsideEachMetalRim()
        {
            var post=System.Array.Find(CrewPost.Posts,p=>p.Id=="maria");
            for (int i=0;i<3000;i++)
            for (int j=0;j<2;j++)
            {
                var key=CrewMotion.Hand(post,j==0,i/60f,0).Key;
                var centre=new Vector2(j==0 ? -.225f : .225f,.01f);
                Assert.That((key-centre).magnitude,Is.LessThan(.053f));
                Assert.That(post.Touch(key).y,Is.EqualTo(1.38f-.617f+CrewPost.PadTop).Within(.0001f));
            }
        }

        [Test]
        public void ShieldHoldsBothPadsThroughoutAugment()
        {
            var maria=System.Array.Find(CrewPost.Posts,p=>p.Id=="maria");
            for (int i=0;i<360;i++)
            for (int j=0;j<2;j++)
            {
                var hand=CrewMotion.Hand(maria,j==0,i/60f,1);
                Assert.That(hand.Pressure,Is.EqualTo(1));
                Assert.That(hand.Lift,Is.Zero);
                var p=maria.Touch(hand.Key);
                Assert.That(p.x,Is.EqualTo(1.33f).Within(.001f));
                Assert.That(p.z,Is.EqualTo(j==0 ? 1.12f : .7f).Within(.001f));
            }
        }

        [Test]
        public void BlinksCloseBothEyesAndActorsAreStaggered()
        {
            int[] closed=new int[5];
            for (int frame=0;frame<1200;frame++)
            {
                int together=0;
                for(int member=0;member<5;member++)
                    if (CrewMotion.Blink(frame/60f,CrewPost.Posts[member],0)>.95f && CrewMotion.Blink(frame/60f,CrewPost.Posts[member],.009f)>.95f)
                    {
                        ++together;
                        ++closed[member];
                    }
                Assert.That(together,Is.LessThan(4));
            }
            foreach (int count in closed) Assert.That(count,Is.InRange(4,34));
        }
    }
}
