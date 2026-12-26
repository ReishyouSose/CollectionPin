namespace CollectionPin.Scripts.Enums
{
    public enum PinType
    {
        MaskShard,
        SilkSpool,
        MemoryLocket,
        CraftMetal,
        ToolKit,
        ToolPouch,
        PaleOil,
        WebShot,// 丝弹

        Unknown = 9,
        Container,//容器
        Map,
        NewIsland,//新航线点位
        NormalRod,
        LavaRod,
        PlasmifiedRod,
        Sea,//需要出海的收集统一放这
        OrderMark,//光标,用于标记顺序

        RedTool = 18,
        BlueTool,//19
        YellowTool,//20
        WhiteTool,//21 法术
        Ability,//22 能力
        SilkHeart,//23 丝之心

        MossBerry = 27,
        PollipHeart,//花芯
        PlasmifiedBlood,//蓝血
        Rock,//爆裂燧甲虫
        Bait,//斯奎布拟饵,
        Egg,//格罗尔蛋,
        Fish,//钓鱼 存档中是Reelbug开头的
        Magnet,//磁石

        CogHeartPart = 36,//机心部件
        CogHeart,
        TwistedBud,//畸芽
        SteelSpines,//钢棘

        MossSoup = 45,//苔藓浓汤
        HoneyDew,//陈年蜜露
        Maggot,//蛆
        Fruit,//硬壳果
        Bacon,//熏肉
        SoulBug,//追寻者
        SoulHermit,//隐士
        SoulChurch,//教堂

        BoneScroll = 54,//骨卷轴
        WeaverEffigy,//编织者雕像
        ChoralCommandment,//圣咏戒律
        RuneHarp,//符文竖琴
        Cylinder,//音筒
        ArcanaEgg,//神秘蛋

        SlabA = 63,//怠惰
        SlabB,//异端
        SlabC,//叛教
        Ward,//白愈
        Doctor,//散茧魂渊钥匙
        Architect,//建筑师
        Searcher,//研究者钥匙
        Bedroom,//庄园寝室
        Brig,//劫掠者牢房

        SimpleKey = 72,
        PlasmiumGland,//生质液腺
        Materium,//物质库
        Farsight,//遥观仪
        Shell,//潜艇贝壳挂坠
        Banner,//钟居旗帜
        LavaLure,//熔岩饵
        LocketLure,//蓝血饵

        HunterV2 = 81,
        HunterV3,
        Reaper,//收割
        Wanderer,//漫游
        Warrior,//野兽
        Witch,//巫妪
        ToolMaster,//建筑师
        Spell,//萨满
        Seafarer,//远航者
    }
}
