using System;
using System.Collections.Generic;

namespace SpaceDragon.Dogfight
{
    // Every outward subject is an authored phrase. A topic can never carry a
    // name, suffix, contact detail or another sentence from the microphone.
    public static class OscarDialogue
    {
        static readonly Dictionary<string, (string Subject, string Fallback)> Topics = new(StringComparer.Ordinal);

        static OscarDialogue()
        {
            void Add(string fallback, params string[] questions)
            {
                foreach (string question in questions)
                    Topics.Add(OscarIntent.Normalize(question), (question, fallback));
            }
            Add("Oscar. The dragon you're sitting in. Mind the ribs.",
                "Who are you?", "Tell me about yourself.", "What are you?", "What is your name?");
            Add("You can hear my heart from the pilot's seat. It's the low one.",
                "Are you alive?", "Are you a dragon?", "Are you a machine?");
            Add("Older than I remember. Younger than I sound, I hope.",
                "How old are you?");
            Add("Better with all of you aboard.",
                "How are you?", "Are you okay?", "How do you feel?", "How are you feeling?");
            Add("Wings out. I'm ready.",
                "Are you ready?");
            Add("Sometimes. I can hear every empty seat.",
                "Do you get lonely?");
            Add("The quiet after a landing, when everyone's still talking at once.",
                "What do you like?", "What do you love?", "What makes you happy?", "What is your favorite thing?");
            Add("That thin blue line at the edge of Earth.",
                "What is your favorite color?");
            Add("Earth. The only one where I've been in a backyard.",
                "What is your favorite planet?");
            Add("Sometimes I roll just to hear what falls out of the seats.",
                "What do you do for fun?");
            Add("A little. I thought the engines would hide it.",
                "Are you scared?", "Are you afraid?", "Do you ever get scared?");
            Add("Hearing a call for help and getting there too late.",
                "What are you afraid of?", "What scares you?", "What makes you nervous?");
            Add("Rain on the roof. Before the stars.",
                "What do you remember?", "What is your earliest memory?", "What is your first memory?", "Do you remember Earth?");
            Add("Of course. You put me back together.",
                "Do you remember us?");
            Add("Just the moment the weight left my wings.",
                "Do you remember your first flight?");
            Add("I remember being sent to help. Before that, there's a gap.",
                "Where are you from?", "Where did you come from?", "Tell me your story.", "Tell me about your past.");
            Add("I wish I knew. I remember the hands that put me back together.",
                "Who made you?", "Who built you?");
            Add("Every hinge tells me where the next feather is. Even with my eyes shut.",
                "Tell me about your wings.", "How do your wings work?", "Can you feel your wings?");
            Add("After a long flight. I never tell the engines.",
                "Do your wings get tired?");
            Add("I like finding the same ones again on the way home.",
                "Do you like the stars?", "What do you see in the stars?", "Tell me about the stars.", "What do the stars look like to you?");
            Add("I do. Especially that first second when the ground lets go.",
                "Do you like flying?", "Do you love flying?", "What is your favorite part of flying?");
            Add("Like stretching after a very long sleep.",
                "What does flying feel like?", "What is it like to fly?", "How does it feel to fly?");
            Add("You're my family. Even when you leave crumbs in my cockpit.",
                "What do you think of our family?", "Do you like our family?", "Do you love us?", "Are we your family?", "What does family mean to you?", "Tell me about our family.");
            Add("I may need a moment to put that into words.",
                "Why?", "Why is that?", "Tell me more.", "Go on.", "What do you mean?", "What else?", "And then?", "What happened next?", "Can you explain?", "Really?");
            Add("Here. Just listening to the stars.",
                "Hello Oscar");
            foreach (var greeting in new[] { "oscar", "hi", "hello", "hi oscar", "hey oscar" })
                Topics.Add(greeting, Topics["hello oscar"]);
        }

        public static bool Match(string words, out string subject, out string fallback)
        {
            subject = fallback = null;
            if (string.IsNullOrWhiteSpace(words) || words.Length > 256) return false;
            string key = OscarIntent.Normalize(words);
            foreach (var prefix in Prefixes)
                if (key.StartsWith(prefix, StringComparison.Ordinal))
                { key = key.Substring(prefix.Length); break; }
            foreach (var suffix in Suffixes)
                if (key.EndsWith(suffix, StringComparison.Ordinal))
                { key = key.Substring(0, key.Length - suffix.Length); break; }
            if (key.StartsWith("whats ", StringComparison.Ordinal)) key = "what is " + key.Substring(6);
            if (!Topics.TryGetValue(key, out var item)) return false;
            subject = item.Subject;
            fallback = item.Fallback;
            return true;
        }

        static readonly string[] Prefixes = { "hey oscar ", "okay oscar ", "ok oscar ", "oscar ", "please ", "could you please ", "will you " };
        static readonly string[] Suffixes = { " please", " oscar" };
    }
}
