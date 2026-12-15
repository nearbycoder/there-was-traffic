using System;
using System.Collections.Generic;

namespace Traffic;

public sealed class LaneDef
{
    public readonly Lane Lane;
    public readonly string Id, Name, Light;             // Light: the time of day this lane brings

    public LaneDef(Lane lane, string id, string name, string light) { Lane = lane; Id = id; Name = name; Light = light; }
}

public sealed class VehicleDef
{
    public readonly string Id, Name;

    public VehicleDef(string id, string name) { Id = id; Name = name; }
}

public sealed class DriverDef
{
    public readonly string Id, Name;

    public DriverDef(string id, string name) { Id = id; Name = name; }
}

public sealed class ItemDef
{
    public readonly Lane Lane;
    public readonly string Id, Name, Line;

    public ItemDef(Lane lane, string id, string name, string line) { Lane = lane; Id = id; Name = name; Line = line; }
}

public sealed class RowDef
{
    public readonly string Id, Name, Line, What;        // What: the effect in plain words
    public readonly Lane? Lane;                         // the lane it belongs to, if any

    public RowDef(string id, string name, string what, string line, Lane? lane = null) { Id = id; Name = name; What = what; Line = line; Lane = lane; }
}

public sealed class NodeDef
{
    public readonly string Id, Name, Line, What;
    public readonly string[] Parents;                   // the node shows up as soon as one of these is owned
    public readonly Lane? Lane;

    public NodeDef(string id, string name, string what, string line, string[] parents, Lane? lane = null) { Id = id; Name = name; What = what; Line = line; Parents = parents; Lane = lane; }
}

public sealed class FlowerDef
{
    public readonly string Id, Name, Line, Perk, Bloom; // Bloom: the perk in full bloom

    public FlowerDef(string id, string name, string line, string perk, string bloom) { Id = id; Name = name; Line = line; Perk = perk; Bloom = bloom; }
}

public sealed class CitationDef
{
    public readonly string Id, Name, For;

    public CitationDef(string id, string name, string how) { Id = id; Name = name; For = how; }
}

/// <summary>What Otto goes back for at the end of a run.</summary>
public sealed class Errand
{
    public readonly string Id, What;

    public Errand(string id, string what) { Id = id; What = what; }
}

public enum Who { Otto, Rhoda }

public readonly struct Bubble
{
    public readonly Who From;
    public readonly string Text;

    public Bubble(Who from, string text) { From = from; Text = text; }
}

/// <summary>All words and lists of the game. The numbers are in Balance.</summary>
public static partial class Content
{
    public const int LaneCount = 6, ItemsPerLane = 5, ItemCount = 30;

    public static readonly LaneDef[] Lanes =
    {
        new LaneDef(Lane.Bike, "bike", "Bikeway", "bright afternoon"),
        new LaneDef(Lane.Road, "road", "Highway", "golden hour"),
        new LaneDef(Lane.Rail, "rail", "Railway", "sunset"),
        new LaneDef(Lane.Water, "water", "Waterway", "dusk"),
        new LaneDef(Lane.Runway, "runway", "Runway", "night"),
        new LaneDef(Lane.Stars, "stars", "Milky Way", "deep night"),
    };

    /// <summary>Vehicles[lane][kind]</summary>
    public static readonly VehicleDef[][] Vehicles =
    {
        new[] { new VehicleDef("cargo_bike", "Cargo Bike"), new VehicleDef("scooter", "Scooter"), new VehicleDef("bike_trailer", "Bike & Trailer") },
        new[] { new VehicleDef("taxi", "Taxi"), new VehicleDef("hatchback", "Hatchback"), new VehicleDef("van", "Delivery Van") },
        new[] { new VehicleDef("steam_engine", "Steam Engine"), new VehicleDef("tram", "Tram"), new VehicleDef("mine_cart", "Mine Cart") },
        new[] { new VehicleDef("tugboat", "Tugboat"), new VehicleDef("swan_boat", "Swan Boat"), new VehicleDef("barge", "Barge") },
        new[] { new VehicleDef("prop_plane", "Propeller Plane"), new VehicleDef("jet", "Little Jet"), new VehicleDef("blimp", "Blimp") },
        new[] { new VehicleDef("rocket", "Rocket"), new VehicleDef("ufo", "Flying Saucer"), new VehicleDef("moon_buggy", "Moon Buggy") },
    };

    /// <summary>The last two drive in the Milky Way only.</summary>
    public static readonly DriverDef[] Drivers =
    {
        new DriverDef("frog", "Frog"), new DriverDef("dog", "Dog"), new DriverDef("hamster", "Hamster"), new DriverDef("duck", "Duck"),
        new DriverDef("sheep", "Sheep"), new DriverDef("bear", "Bear"), new DriverDef("fox", "Fox"), new DriverDef("raccoon", "Raccoon"),
        new DriverDef("penguin", "Penguin"), new DriverDef("owl", "Owl"), new DriverDef("alien", "Alien"), new DriverDef("astromouse", "Astronaut Mouse"),
    };

    public static readonly ItemDef[] Items =
    {
        new ItemDef(Lane.Bike, "baguette", "Baguette", "One end is missing. Nobody saw anything."),
        new ItemDef(Lane.Bike, "bike_bell", "Bike Bell", "Ding. That's the whole item."),
        new ItemDef(Lane.Bike, "newspaper", "Newspaper", "Headline: ROAD STILL THERE."),
        new ItemDef(Lane.Bike, "lunchbox", "Lunchbox", "Contains one olive. Somebody was looking forward to it."),
        new ItemDef(Lane.Bike, "helmet", "Helmet", "Fits a melon perfectly. Ask the melon."),

        new ItemDef(Lane.Road, "traffic_cone", "Traffic Cone", "Technically, you're the one blocking the road now."),
        new ItemDef(Lane.Road, "fuzzy_dice", "Fuzzy Dice", "You rolled soft."),
        new ItemDef(Lane.Road, "spare_tire", "Spare Tire", "It was spare. Now somebody's walking."),
        new ItemDef(Lane.Road, "coffee", "Takeaway Coffee", "Somebody called \"Kriss\" wants this back."),
        new ItemDef(Lane.Road, "air_freshener", "Air Freshener", "Scent: New Snail."),

        new ItemDef(Lane.Rail, "suitcase", "Suitcase", "Stickers from eleven places, all with better traffic."),
        new ItemDef(Lane.Rail, "pocket_watch", "Pocket Watch", "Runs slow. We like it."),
        new ItemDef(Lane.Rail, "whistle", "Conductor's Whistle", "Extremely loud. Nobody moved."),
        new ItemDef(Lane.Rail, "coal", "Lump of Coal", "Either fuel or feedback."),
        new ItemDef(Lane.Rail, "ticket", "Return Ticket", "Valid yesterday."),

        new ItemDef(Lane.Water, "anchor", "Anchor", "Explains the speed."),
        new ItemDef(Lane.Water, "rubber_duck", "Rubber Duck", "He's the captain. Don't make it weird."),
        new ItemDef(Lane.Water, "bottle", "Message in a Bottle", "\"Running late. Strong current. Start without me.\""),
        new ItemDef(Lane.Water, "life_ring", "Life Ring", "A doughnut for emergencies."),
        new ItemDef(Lane.Water, "crab", "Crab", "Not cargo. This is just his stop."),

        new ItemDef(Lane.Runway, "peanuts", "Bag of Peanuts", "Contains one (1) peanut."),
        new ItemDef(Lane.Runway, "neck_pillow", "Neck Pillow", "Snails don't have necks. He loves it."),
        new ItemDef(Lane.Runway, "black_box", "Black Box", "It's orange. Don't ask."),
        new ItemDef(Lane.Runway, "pilot_hat", "Pilot's Hat", "Confidence, in hat form."),
        new ItemDef(Lane.Runway, "perfume", "Duty-Free Perfume", "Notes of kerosene and hope."),

        new ItemDef(Lane.Stars, "moon_rock", "Moon Rock", "A rock with a very good story."),
        new ItemDef(Lane.Stars, "space_helmet", "Space Helmet", "Please breathe on the inside only."),
        new ItemDef(Lane.Stars, "alien_ticket", "Alien Parking Ticket", "Issued 4,000 years ago. Still unpaid."),
        new ItemDef(Lane.Stars, "star_jar", "Jar of Stars", "Don't shake it. They were asleep."),
        new ItemDef(Lane.Stars, "tiny_planet", "Tiny Planet", "Somebody lives there. They're late too."),
    };

    /// <summary>Roadworks, in the order the rows are shown.</summary>
    public static readonly RowDef[] Rows =
    {
        new RowDef("wait1", "Shorter Wait I", "Fewer presses per green light", "We have moved the decimal point on patience."),
        new RowDef("rush1", "Rush Minute", "Two vehicles per green light", "Studies show more traffic causes more traffic."),
        new RowDef("val_bike", "Express Couriers", "Bikeway cargo is worth more", "Faster bikes, longer baguettes.", Lane.Bike),
        new RowDef("lane_road", "Highway", "Opens it, then more of its traffic", "Two lanes of pure progress.", Lane.Road),
        new RowDef("val_road", "Premium Unleaded", "Highway cargo is worth more", "The cones are artisanal now.", Lane.Road),
        new RowDef("billboard", "Billboard", "More value for every different item found this run", "\"YOUR LOST PROPERTY HERE.\""),
        new RowDef("rush2", "Rush Hour", "Three vehicles per green light", "Studies show more traffic causes more traffic."),
        new RowDef("lane_rail", "Railway", "Opens it, then more of its traffic", "Runs through the middle of everything.", Lane.Rail),
        new RowDef("val_rail", "First Class", "Railway cargo is worth more", "The coal has a doily.", Lane.Rail),
        new RowDef("wait2", "Shorter Wait II", "Fewer presses per green light", "We have moved the decimal point on patience."),
        new RowDef("toll1", "Toll Booth", "Every press pays", "Exact change only."),
        new RowDef("lane_water", "Waterway", "Opens it, then more of its traffic", "We flooded it on purpose.", Lane.Water),
        new RowDef("val_water", "Deeper Pockets", "Waterway cargo is worth more", "The crab negotiates.", Lane.Water),
        new RowDef("rush3", "Rush Year", "Four vehicles per green light", "Studies show more traffic causes more traffic."),
        new RowDef("toll2", "Toll Plaza", "Every press pays a lot", "Now with a gift shop."),
        new RowDef("lane_runway", "Runway", "Opens it, then more of its traffic", "Please return your seats to the upright position.", Lane.Runway),
        new RowDef("val_runway", "Duty Free", "Runway cargo is worth more", "Not free.", Lane.Runway),
        new RowDef("wait3", "Shorter Wait III", "Fewer presses per green light", "We have moved the decimal point on patience."),
        new RowDef("lane_stars", "Milky Way", "Opens it, then more of its traffic", "Council approved it. They did not look up.", Lane.Stars),
        new RowDef("val_stars", "Star Quality", "Milky Way cargo is worth more", "Five stars. One of them is yours.", Lane.Stars),
        new RowDef("walk", "WALK", "The other side of the street", "You may cross."),
    };

    /// <summary>The Shell, in the order the nodes sit on the spiral, from the centre to the mouth.</summary>
    public static readonly NodeDef[] Nodes =
    {
        new NodeDef("whorl1", "First Whorl", "All cargo is worth more", "More shell. More everything.", new string[0]),
        new NodeDef("look", "Look Both Ways", "Vehicles open when you hover or drag over them", "Then look again. It startles them.", new[] { "whorl1" }),
        new NodeDef("pigeon1", "Pigeon", "A pigeon pecks the button", "Fully qualified. Ask to see the hat.", new[] { "whorl1" }),
        new NodeDef("lucky", "Good Manners", "A press may count twice", "You pressed. It said thank you and pressed back.", new[] { "whorl1" }),
        new NodeDef("tail", "Tailgaters", "An opened vehicle may bring another one", "The one behind took a great interest in the one in front.", new[] { "whorl1" }),
        new NodeDef("scenic_road", "Scenic Route: Highway", "More traffic on the Highway", "Past the big cone.", new[] { "whorl1" }, Lane.Road),
        new NodeDef("reach", "Wide Load", "Bigger reach for opening and collecting", "Please allow extra room for enthusiasm.", new[] { "look" }),
        new NodeDef("paint", "Wet Paint", "Vehicles that splash through it are worth ×3", "There was a sign.", new[] { "tail" }),
        new NodeDef("idle", "Already Idling", "A few vehicles are waiting when you set off", "They left early, to be stuck sooner.", new[] { "scenic_road", "tail" }),
        new NodeDef("wave", "Green Wave", "Keep pressing and every press counts for more", "Every light agrees with you. Briefly.", new[] { "lucky" }),
        new NodeDef("cart", "Flower Cart", "The florist sets up on the pavement", "Mabel. Tortoise. Has never once been late, or early.", new[] { "reach" }),
        new NodeDef("whorl2", "Second Whorl", "All cargo is worth more again", "He'll grow into it.", new[] { "paint", "wave" }),
        new NodeDef("glove", "Glove Compartment", "Keep some of your lettuce when you go back", "Nobody has ever found gloves in one.", new[] { "whorl2" }),
        new NodeDef("pigeon2", "Second Pigeon", "Another pigeon pecks the button", "The first one put in a good word.", new[] { "pigeon1" }),
        new NodeDef("scenic_rail", "Scenic Route: Railway", "More traffic on the Railway", "Leaves on the line. Nice ones.", new[] { "scenic_road" }, Lane.Rail),
        new NodeDef("paint2", "Bigger Puddle", "More vehicles get splashed", "There were two signs.", new[] { "paint" }),
        new NodeDef("mole", "Mole on the Inside", "A mole opens vehicles from below", "Nobody ever checks the road from underneath.", new[] { "idle", "paint" }),
        new NodeDef("coffee", "Coffee for Pigeons", "Pigeons peck faster", "Somebody should not have done that.", new[] { "pigeon2" }),
        new NodeDef("cart2", "Regular Customer", "Flowers cost less", "She has stopped asking who they're for.", new[] { "cart" }),
        new NodeDef("sweep", "Street Sweeper", "A little sweeper collects cargo by itself", "Paid by the baguette.", new[] { "reach" }),
        new NodeDef("scenic_water", "Scenic Route: Waterway", "More traffic on the Waterway", "Follow the duck.", new[] { "scenic_rail" }, Lane.Water),
        new NodeDef("foot", "Lead Foot", "Some presses are stomps and count ×4", "He only has the one. Use it.", new[] { "wave" }),
        new NodeDef("pigeon3", "Third Pigeon", "Another pigeon pecks the button", "Here about the other two.", new[] { "coffee" }),
        new NodeDef("scenic_runway", "Scenic Route: Runway", "More traffic on the Runway", "Twice around the lighthouse.", new[] { "scenic_water" }, Lane.Runway),
        new NodeDef("toll", "Toll Pass", "Start with the toll booth, and it pays far more", "The booth knows you by name.", new[] { "cart2", "pigeon3" }),
        new NodeDef("carpool", "Carpool", "Long queues stack up on each other's roofs, with a bonus", "Good for the planet. Hard on the roof.", new[] { "mole", "scenic_water" }),
        new NodeDef("bender", "Fender Bender", "Opening one vehicle may open its neighbours", "Everybody got out to have a look.", new[] { "carpool" }),
        new NodeDef("scenic_stars", "Scenic Route: Milky Way", "More traffic on the Milky Way", "Left at the bear.", new[] { "scenic_runway" }, Lane.Stars),
        new NodeDef("foot2", "Heavier Foot", "Stomps count ×8", "They felt that one in the next street.", new[] { "foot" }),
        new NodeDef("pigeon4", "Committee of Pigeons", "A fourth pigeon pecks the button", "They took a vote. It was to keep pressing.", new[] { "pigeon3" }),
        new NodeDef("sink", "Sinkhole", "Swallowed vehicles come back carrying ×10", "The council is aware of the hole.", new[] { "glove", "bender" }),
        new NodeDef("right", "Right of Way", "WALK goes on sale", "It was yours all along.", new[] { "sink" }),
    };

    public static readonly FlowerDef[] Flowers =
    {
        new FlowerDef("daisy", "Daisy", "The classic choice for this sort of decision.", "All cargo +10%", "All cargo +20%"),
        new FlowerDef("tulip", "Tulip", "Stands up straight. Judges you for not.", "Highway cargo +15%", "Highway cargo +30%"),
        new FlowerDef("sunflower", "Sunflower", "Follows the sun. Late for everything.", "Ice cream truck 20% more often", "Ice cream truck 40% more often"),
        new FlowerDef("rose", "Rose", "Ow.", "Stomp chance +2%", "Stomp chance +4%"),
        new FlowerDef("forget_me_not", "Forget-Me-Not", "He forgot it twice.", "Glove Compartment keeps 2% more", "Glove Compartment keeps 4% more"),
        new FlowerDef("dandelion", "Dandelion", "Make a wish. He wished for a bus lane.", "Tailgater chance +3%", "Tailgater chance +6%"),
        new FlowerDef("cactus", "Cactus", "Low maintenance. High risk.", "Every 100th press counts ×25", "Every 100th press counts ×50"),
        new FlowerDef("broccoli", "Broccoli", "Technically a flower.", "All cargo +10%", "All cargo +20%"),
        new FlowerDef("cauliflower", "Cauliflower", "Formal broccoli.", "Railway cargo +15%", "Railway cargo +30%"),
        new FlowerDef("flytrap", "Venus Flytrap", "Keep it away from the lettuce.", "Pigeons peck 10% faster", "Pigeons peck 20% faster"),
        new FlowerDef("plastic", "Plastic Flower", "Will outlive us all.", "Green Wave fades 15% slower", "Green Wave fades 30% slower"),
        new FlowerDef("lavender", "Lavender", "Calm, in stem form.", "Every claim pays +1 Patience", "Every claim pays +2 Patience"),
        new FlowerDef("bluebell", "Bluebell", "Rings when nobody is listening.", "Fender bender chance +2%", "Fender bender chance +4%"),
        new FlowerDef("water_lily", "Water Lily", "Came with its own lane.", "Waterway cargo +15%", "Waterway cargo +30%"),
    };

    public static readonly CitationDef[] Citations =
    {
        new CitationDef("c_press1", "Loitering", "100 presses"),
        new CitationDef("c_press2", "Repeat Offender", "1,000 presses"),
        new CitationDef("c_press3", "Button Abuse", "10,000 presses, pigeons included"),
        new CitationDef("c_open1", "Rubbernecking", "open 100 vehicles"),
        new CitationDef("c_open2", "Obstructing Traffic", "open 2,000 vehicles"),
        new CitationDef("c_back1", "Illegal U-Turn", "go back for something"),
        new CitationDef("c_back2", "Frequent U-Turns", "go back five times"),
        new CitationDef("c_book", "Finders Keepers", "find all 30 kinds of cargo"),
        new CitationDef("c_litter", "Littering", "30 items lying on the road at once"),
        new CitationDef("c_jam", "Blocking the Box", "40 vehicles waiting at once"),
        new CitationDef("c_wave", "Failure to Yield", "hold a full Green Wave for 20 seconds"),
        new CitationDef("c_paint", "Fresh Paint", "open 50 painted vehicles"),
        new CitationDef("c_idle", "Idling", "touch nothing for 60 seconds"),
        new CitationDef("c_pigeon", "Feeding the Pigeons", "have four pigeons at work"),
        new CitationDef("c_ice", "Brain Freeze", "catch 10 ice cream trucks"),
        new CitationDef("c_bloom", "Petal to the Metal", "three flowers in full bloom"),
        new CitationDef("c_bouquet", "Over-Florist", "own all 14 flowers"),
        new CitationDef("c_toll", "Toll Fraud", "earn a billion lettuce from pressing"),
        new CitationDef("c_speed", "Speeding", "reach the Milky Way within 2 minutes of setting off"),
        new CitationDef("c_stack", "Double Parking", "open a stack of five"),
        new CitationDef("c_lettuce", "Possession of Salad", "hold a quadrillion lettuce"),
        new CitationDef("c_walk", "Jaywalking", "cross the road"),
    };

    public static int Row(string id) => Find(rowIndex, id);
    public static int Node(string id) => Find(nodeIndex, id);
    public static int Flower(string id) => Find(flowerIndex, id);
    public static int Citation(string id) => Find(citationIndex, id);
    public static int Item(string id) => Find(itemIndex, id);

    static readonly Dictionary<string, int> rowIndex = Index(Rows, r => r.Id);
    static readonly Dictionary<string, int> nodeIndex = Index(Nodes, n => n.Id);
    static readonly Dictionary<string, int> flowerIndex = Index(Flowers, f => f.Id);
    static readonly Dictionary<string, int> citationIndex = Index(Citations, c => c.Id);
    static readonly Dictionary<string, int> itemIndex = Index(Items, i => i.Id);

    static int Find(Dictionary<string, int> index, string id) => id != null && index.TryGetValue(id, out int i) ? i : -1;

    static Dictionary<string, int> Index<T>(T[] list, Func<T, string> id)
    {
        var index = new Dictionary<string, int>(list.Length);
        for (int i = 0; i < list.Length; i++) index.Add(id(list[i]), i);
        return index;
    }
}
