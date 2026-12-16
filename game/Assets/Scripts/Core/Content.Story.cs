using System.Collections.Generic;

namespace Traffic;

public static partial class Content
{
    /// <summary>Errands[0] is what he goes back for after run 1. After the ninth there is nothing left to fetch, so the last few take turns.</summary>
    public static readonly Errand[] Errands =
    {
        new Errand("bow_tie", "his bow tie"),
        new Errand("bouquet", "flowers for her"),
        new Errand("glasses", "his glasses"),
        new Errand("umbrella", "an umbrella, in case"),
        new Errand("oven_mitt", "to check the oven. It was off."),
        new Errand("cake", "the cake. Since the oven was on now."),
        new Errand("mints", "breath mints (garlic lettuce)"),
        new Errand("big_bouquet", "new flowers. The old ones wilted. It's been a while."),
        new Errand("minute", "nothing. He just needed a minute."),
        new Errand("door", "to check the door. It was locked."),
        new Errand("nap", "a nap. A short one."),
        new Errand("again", "to check the door again."),
    };

    const int ErrandsOnce = 9;

    /// <summary>What he goes back for at the end of this run.</summary>
    public static Errand ErrandAfter(int run) => run <= ErrandsOnce ? Errands[run < 1 ? 0 : run - 1] : Errands[ErrandsOnce + (run - ErrandsOnce - 1) % (Errands.Length - ErrandsOnce)];

    public static readonly string[] Seasons = { "spring", "summer", "autumn", "winter" };

    /// <summary>Run 1 is spring.</summary>
    public static int Season(int run) => (run < 1 ? 0 : run - 1) % 4;

    /// <summary>Text messages by key. Each is told once, when Game.Story is raised with its key. "end" and "after" belong to the closing scene.</summary>
    public static readonly Dictionary<string, Bubble[]> Messages = new Dictionary<string, Bubble[]>
    {
        ["start"] = Talk(O("On my way!"), R("No hurry, honestly")),
        ["lettuce"] = Talk(O("Just at the crossing. Five minutes")),
        ["road"] = Talk(O("Tiny delay. There's a road here now?"), R("Roads happen")),
        ["claim"] = Talk(R("Take your time. Really")),
        ["back1"] = Talk(O("Quick question. Is it a bow tie sort of place"), R("It's a soup sort of place")),
        ["rail"] = Talk(O("Do you remember there being a railway"), R("You'd think I'd have noticed")),
        ["back2"] = Talk(O("Back in a second. Don't look out the window"), R("I can't see a window from here")),
        ["water"] = Talk(O("How do you feel about boats"), R("In general, or right now")),
        ["back3"] = Talk(O("I've been waving at you for ten minutes. It's a bollard"), R("Did it wave back")),
        ["back4"] = Talk(O("It might rain"), R("It might")),
        ["runway"] = Talk(O("If you can hear a plane, I'm right behind it"), R("Ha. Same")),
        ["back5"] = Talk(O("Had to check the oven"), R("Was it off"), O("It was off")),
        ["stars"] = Talk(O("You won't believe what's between us"), R("Try me"), O("The galaxy"), R("…small world")),
        ["back6"] = Talk(O("It was off, so I turned it on and made a cake"), R("That's the best reason anyone's ever been late")),
        ["back7"] = Talk(O("Unrelated question. How do you feel about garlic"), R("Two minutes, I have to go back for something too")),
        ["back8"] = Talk(O("The flowers wilted. Getting new flowers"), R("You got me flowers?"), O("No")),
        ["back9"] = Talk(O("I didn't forget anything this time. I just went home for a minute"), R("I know. Me too")),
        ["walk"] = Talk(O("I think this is it"), R("I can see the door")),
        ["end"] = Talk(O("Sorry I'm late. There was traffic."), R("I just got here.")),
        ["after"] = Talk(R("My place is just across the street")),
    };

    /// <summary>The first minute, one line per step: for mouse and fingers, for the controller, and for the keyboard alone. See Game.Lesson.</summary>
    public static readonly string[] Lessons = { "PRESS", "AGAIN", "GOOD. MORE.", "TAP THE BIKE", "PICK IT UP", "NOW SPEND IT" };
    public static readonly string[] PadLessons = { "PRESS A", "AGAIN", "GOOD. MORE.", "OPEN IT WITH X", "PICK IT UP", "SPEND IT WITH Y" };
    public static readonly string[] KeyLessons = { "PRESS SPACE", "AGAIN", "GOOD. MORE.", "OPEN IT WITH TAB", "PICK IT UP", "SPEND IT WITH 1" };
    /// <summary>For somebody who presses again and again: with a finger or the mouse, with a controller, with the keyboard.</summary>
    public static readonly string[] HoldLines = { "OR HOLD IT", "OR HOLD A", "OR HOLD SPACE" };

    public static readonly string[] IdleLines =
    {
        "WAIT", "WAIT, BUT NICELY", "YOUR PRESS HAS BEEN NOTED", "PRESSING HARDER DOES NOT HELP", "(IT HELPS)", "THANK YOU FOR HOLDING",
        "YOU ARE NUMBER 1 IN THE QUEUE", "THE QUEUE IS YOU", "THIS BUTTON IS CONNECTED", "WE CHECKED", "LOOK BOTH WAYS. THEN LOOK AGAIN",
        "A SNAIL IS NOT A VEHICLE", "ESTIMATED WAIT: YES", "PLEASE DO NOT FEED THE PIGEONS", "THE PIGEONS WORK HERE",
        "WALK: 100,000,000,000,000,000 LETTUCE",
    };

    public static readonly string[] GreenLines = { "GREEN! SORT OF", "TRAFFIC!", "HERE THEY COME", "NOT YET THOUGH" };

    public static readonly string[] NightLines = { "NIGHT RATE APPLIES", "THE STARS ARE A CROSSING TOO" };

    static Bubble O(string text) => new Bubble(Who.Otto, text);
    static Bubble R(string text) => new Bubble(Who.Rhoda, text);
    static Bubble[] Talk(params Bubble[] bubbles) => bubbles;
}
