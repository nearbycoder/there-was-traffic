namespace Traffic;

/// <summary>Places in Content.Rows.</summary>
static class RowAt
{
    public static readonly int Wait1 = Content.Row("wait1"), Wait2 = Content.Row("wait2"), Wait3 = Content.Row("wait3"),
        Rush1 = Content.Row("rush1"), Rush2 = Content.Row("rush2"), Rush3 = Content.Row("rush3"), Billboard = Content.Row("billboard"),
        Toll1 = Content.Row("toll1"), Toll2 = Content.Row("toll2"), Walk = Content.Row("walk");
    public static readonly int[] Lanes = { -1, Content.Row("lane_road"), Content.Row("lane_rail"), Content.Row("lane_water"), Content.Row("lane_runway"), Content.Row("lane_stars") };
    public static readonly int[] Values = { Content.Row("val_bike"), Content.Row("val_road"), Content.Row("val_rail"), Content.Row("val_water"), Content.Row("val_runway"), Content.Row("val_stars") };
}

/// <summary>Places in Content.Nodes.</summary>
static class NodeAt
{
    public static readonly int Whorl1 = Content.Node("whorl1"), Whorl2 = Content.Node("whorl2"), Look = Content.Node("look"), Lucky = Content.Node("lucky"),
        Tail = Content.Node("tail"), Reach = Content.Node("reach"), Pigeon1 = Content.Node("pigeon1"), Pigeon2 = Content.Node("pigeon2"),
        Pigeon3 = Content.Node("pigeon3"), Pigeon4 = Content.Node("pigeon4"), Paint = Content.Node("paint"), Paint2 = Content.Node("paint2"),
        Idle = Content.Node("idle"), Cart = Content.Node("cart"), Cart2 = Content.Node("cart2"), Wave = Content.Node("wave"), Mole = Content.Node("mole"),
        Sweep = Content.Node("sweep"), Coffee = Content.Node("coffee"), Foot = Content.Node("foot"), Foot2 = Content.Node("foot2"), Toll = Content.Node("toll"),
        Carpool = Content.Node("carpool"), Glove = Content.Node("glove"), Bender = Content.Node("bender"), Sink = Content.Node("sink"), Right = Content.Node("right");
    public static readonly int[] Scenic = { -1, Content.Node("scenic_road"), Content.Node("scenic_rail"), Content.Node("scenic_water"), Content.Node("scenic_runway"), Content.Node("scenic_stars") };
}

/// <summary>Places in Content.Flowers.</summary>
static class FlowerAt
{
    public static readonly int Daisy = Content.Flower("daisy"), Tulip = Content.Flower("tulip"), Sunflower = Content.Flower("sunflower"), Rose = Content.Flower("rose"),
        ForgetMeNot = Content.Flower("forget_me_not"), Dandelion = Content.Flower("dandelion"), Cactus = Content.Flower("cactus"), Broccoli = Content.Flower("broccoli"),
        Cauliflower = Content.Flower("cauliflower"), Flytrap = Content.Flower("flytrap"), Plastic = Content.Flower("plastic"), Lavender = Content.Flower("lavender"),
        Bluebell = Content.Flower("bluebell"), WaterLily = Content.Flower("water_lily");
}

/// <summary>Places in Content.Citations.</summary>
static class CitationAt
{
    public static readonly int Press1 = Content.Citation("c_press1"), Press2 = Content.Citation("c_press2"), Press3 = Content.Citation("c_press3"),
        Open1 = Content.Citation("c_open1"), Open2 = Content.Citation("c_open2"), Back1 = Content.Citation("c_back1"), Back2 = Content.Citation("c_back2"),
        Book = Content.Citation("c_book"), Litter = Content.Citation("c_litter"), Jam = Content.Citation("c_jam"), Wave = Content.Citation("c_wave"),
        Paint = Content.Citation("c_paint"), Idle = Content.Citation("c_idle"), Pigeon = Content.Citation("c_pigeon"), Ice = Content.Citation("c_ice"),
        Bloom = Content.Citation("c_bloom"), Bouquet = Content.Citation("c_bouquet"), Toll = Content.Citation("c_toll"), Speed = Content.Citation("c_speed"),
        Stack = Content.Citation("c_stack"), Lettuce = Content.Citation("c_lettuce"), Walk = Content.Citation("c_walk");
}
