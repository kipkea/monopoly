using System.Collections.Generic;
using UnityEngine;

namespace Monopoly.Shared.Config
{
    public static class DefaultThaiConfigFactory
    {
        public static GameConfig Create()
        {
            var config = new GameConfig
            {
                ConfigVersion = "1.0.0",
                GameTitle = "เกมเศรษฐี ประเทศไทย (Thai Monopoly 3D)",
                Rules = new GameRulesConfig(),
                Tiles = CreateDefaultThaiTiles(),
                ChanceCards = CreateChanceCards(),
                CommunityChestCards = CreateCommunityCards(),
                ModelOverrides = CreateDefaultModelOverrides()
            };
            return config;
        }

        private static List<ModelOverrideConfig> CreateDefaultModelOverrides()
        {
            var list = new List<ModelOverrideConfig>();
            foreach (var key in StandardModelKeys.AllStandardKeys)
            {
                list.Add(new ModelOverrideConfig
                {
                    ObjectKey = key,
                    BundleFileName = "",
                    AssetName = "",
                    Scale = Vector3.one,
                    PositionOffset = Vector3.zero,
                    RotationEuler = Vector3.zero
                });
            }
            return list;
        }

        private static List<TileConfig> CreateDefaultThaiTiles()
        {
            return new List<TileConfig>
            {
                Special(0, "จุดเริ่มต้น (GO)", TileType.Go),
                Prop(1, "นครนายก", ColorGroup.Brown, 600, 500, new[] { 20, 100, 300, 900, 1600, 2500 }),
                Special(2, "หีบสมบัติ", TileType.CommunityChest),
                Prop(3, "ฉะเชิงเทรา", ColorGroup.Brown, 600, 500, new[] { 40, 200, 600, 1800, 3200, 4500 }),
                Tax(4, "ภาษีเงินได้", 2000),
                Transport(5, "สถานีรถไฟหัวลำโพง", 2000),
                Prop(6, "พระนครศรีอยุธยา", ColorGroup.LightBlue, 1000, 500, new[] { 60, 300, 900, 2700, 4000, 5500 }),
                Special(7, "เสี่ยงดวง", TileType.Chance),
                Prop(8, "ลพบุรี", ColorGroup.LightBlue, 1000, 500, new[] { 60, 300, 900, 2700, 4000, 5500 }),
                Prop(9, "สระบุรี", ColorGroup.LightBlue, 1200, 500, new[] { 80, 400, 1000, 3000, 4500, 6000 }),

                Special(10, "คุก / เยี่ยมคุก", TileType.Jail),
                Prop(11, "กาญจนบุรี", ColorGroup.Pink, 1400, 1000, new[] { 100, 500, 1500, 4500, 6250, 7500 }),
                Utility(12, "การไฟฟ้า", 1500),
                Prop(13, "สุพรรณบุรี", ColorGroup.Pink, 1400, 1000, new[] { 100, 500, 1500, 4500, 6250, 7500 }),
                Prop(14, "นครปฐม", ColorGroup.Pink, 1600, 1000, new[] { 120, 600, 1800, 5000, 7000, 9000 }),
                Transport(15, "ท่าเรือคลองเตย", 2000),
                Prop(16, "ราชบุรี", ColorGroup.Orange, 1800, 1000, new[] { 140, 700, 2000, 5500, 7500, 9500 }),
                Special(17, "หีบสมบัติ", TileType.CommunityChest),
                Prop(18, "เพชรบุรี", ColorGroup.Orange, 1800, 1000, new[] { 140, 700, 2000, 5500, 7500, 9500 }),
                Prop(19, "หัวหิน", ColorGroup.Orange, 2000, 1000, new[] { 160, 800, 2200, 6000, 8000, 10000 }),

                Special(20, "จอดรถฟรี", TileType.FreeParking),
                Prop(21, "นครราชสีมา", ColorGroup.Red, 2200, 1500, new[] { 180, 900, 2500, 7000, 8750, 10500 }),
                Special(22, "เสี่ยงดวง", TileType.Chance),
                Prop(23, "ขอนแก่น", ColorGroup.Red, 2200, 1500, new[] { 180, 900, 2500, 7000, 8750, 10500 }),
                Prop(24, "อุดรธานี", ColorGroup.Red, 2400, 1500, new[] { 200, 1000, 3000, 7500, 9250, 11000 }),
                Transport(25, "สนามบินดอนเมือง", 2000),
                Prop(26, "เชียงราย", ColorGroup.Yellow, 2600, 1500, new[] { 220, 1100, 3300, 8000, 9750, 11500 }),
                Prop(27, "ลำปาง", ColorGroup.Yellow, 2600, 1500, new[] { 220, 1100, 3300, 8000, 9750, 11500 }),
                Utility(28, "การประปา", 1500),
                Prop(29, "เชียงใหม่", ColorGroup.Yellow, 2800, 1500, new[] { 240, 1200, 3600, 8500, 10250, 12000 }),

                Special(30, "ไปเข้าคุก!", TileType.GoToJail),
                Prop(31, "ชลบุรี", ColorGroup.Green, 3000, 2000, new[] { 260, 1300, 3900, 9000, 11000, 12750 }),
                Prop(32, "พัทยา", ColorGroup.Green, 3000, 2000, new[] { 260, 1300, 3900, 9000, 11000, 12750 }),
                Special(33, "หีบสมบัติ", TileType.CommunityChest),
                Prop(34, "ระยอง", ColorGroup.Green, 3200, 2000, new[] { 280, 1500, 4500, 10000, 12000, 14000 }),
                Transport(35, "สนามบินสุวรรณภูมิ", 2000),
                Special(36, "เสี่ยงดวง", TileType.Chance),
                Prop(37, "ภูเก็ต", ColorGroup.DarkBlue, 3500, 2000, new[] { 350, 1750, 5000, 11000, 13000, 15000 }),
                Tax(38, "ภาษีฟุ่มเฟือย", 1000),
                Prop(39, "กรุงเทพมหานคร", ColorGroup.DarkBlue, 4000, 2000, new[] { 500, 2000, 6000, 14000, 17000, 20000 })
            };
        }

        private static TileConfig Prop(int index, string name, ColorGroup group, int price, int houseCost, int[] rents)
        {
            return new TileConfig
            {
                Index = index,
                Name = name,
                Type = TileType.Property,
                ColorGroup = group,
                Price = price,
                HouseCost = houseCost,
                MortgageValue = price / 2,
                Rents = rents
            };
        }

        private static TileConfig Transport(int index, string name, int price)
        {
            return new TileConfig
            {
                Index = index,
                Name = name,
                Type = TileType.Transport,
                ColorGroup = ColorGroup.Transport,
                Price = price,
                HouseCost = 0,
                MortgageValue = price / 2,
                Rents = new[] { 250, 500, 1000, 2000, 2000, 2000 }
            };
        }

        private static TileConfig Utility(int index, string name, int price)
        {
            return new TileConfig
            {
                Index = index,
                Name = name,
                Type = TileType.Utility,
                ColorGroup = ColorGroup.Utility,
                Price = price,
                HouseCost = 0,
                MortgageValue = price / 2,
                Rents = new[] { 40, 100, 100, 100, 100, 100 } // Multiplier * dice sum (x40 or x100)
            };
        }

        private static TileConfig Tax(int index, string name, int taxAmount)
        {
            return new TileConfig
            {
                Index = index,
                Name = name,
                Type = TileType.Tax,
                ColorGroup = ColorGroup.None,
                TaxAmount = taxAmount
            };
        }

        private static TileConfig Special(int index, string name, TileType type)
        {
            return new TileConfig
            {
                Index = index,
                Name = name,
                Type = type,
                ColorGroup = ColorGroup.None
            };
        }

        private static List<CardConfig> CreateChanceCards()
        {
            return new List<CardConfig>
            {
                new CardConfig { Deck = CardDeckType.Chance, Title = "เดินทางไปจุดเริ่มต้น", Description = "เดินไปที่จุดเริ่มต้น (GO) รับเงินเดือนทันที", ActionType = CardActionType.MoveToTile, TargetTileIndex = 0 },
                new CardConfig { Deck = CardDeckType.Chance, Title = "เที่ยวกรุงเทพมหานคร", Description = "เดินทางไปกรุงเทพมหานครทันที", ActionType = CardActionType.MoveToTile, TargetTileIndex = 39 },
                new CardConfig { Deck = CardDeckType.Chance, Title = "เที่ยวเชียงใหม่", Description = "เดินทางไปเชียงใหม่ (ผ่านจุดเริ่มต้นรับเงิน)", ActionType = CardActionType.MoveToTile, TargetTileIndex = 29 },
                new CardConfig { Deck = CardDeckType.Chance, Title = "ถูกรางวัลสลาก", Description = "รับเงินรางวัล 1,500 บาท", ActionType = CardActionType.GainMoney, Value = 1500 },
                new CardConfig { Deck = CardDeckType.Chance, Title = "ใบสั่งจราจร", Description = "จ่ายค่าปรับ 500 บาท", ActionType = CardActionType.PayMoney, Value = 500 },
                new CardConfig { Deck = CardDeckType.Chance, Title = "ถอยหลัง 3 ช่อง", Description = "เดินถอยหลัง 3 ช่อง", ActionType = CardActionType.MoveSteps, Value = -3 },
                new CardConfig { Deck = CardDeckType.Chance, Title = "เข้าคุกทันที!", Description = "ไปเข้าคุกโดยไม่ได้รับเงินผ่านจุดเริ่มต้น", ActionType = CardActionType.GoToJail },
                new CardConfig { Deck = CardDeckType.Chance, Title = "บัตรออกจากคุกฟรี", Description = "เก็บไว้ใช้ตอนติดคุกได้ 1 ครั้ง", ActionType = CardActionType.GetOutOfJailFree },
                new CardConfig { Deck = CardDeckType.Chance, Title = "ซ่อมแซมอาคาร", Description = "จ่ายค่าซ่อมบ้านหลังละ 250 บาท โรงแรมหลังละ 1,000 บาท", ActionType = CardActionType.RepairsPerHouseAndHotel, Value = 250, SecondaryValue = 1000 },
                new CardConfig { Deck = CardDeckType.Chance, Title = "เลี้ยงเพื่อนทั้งวง", Description = "จ่ายให้ผู้เล่นทุกคนคนละ 500 บาท", ActionType = CardActionType.PayAllPlayers, Value = 500 }
            };
        }

        private static List<CardConfig> CreateCommunityCards()
        {
            return new List<CardConfig>
            {
                new CardConfig { Deck = CardDeckType.CommunityChest, Title = "โบนัสประจำปี", Description = "รับเงินปันผลจากธนาคาร 2,000 บาท", ActionType = CardActionType.GainMoney, Value = 2000 },
                new CardConfig { Deck = CardDeckType.CommunityChest, Title = "คืนภาษี", Description = "ได้รับเงินคืนภาษี 1,000 บาท", ActionType = CardActionType.GainMoney, Value = 1000 },
                new CardConfig { Deck = CardDeckType.CommunityChest, Title = "ค่ารักษาพยาบาล", Description = "จ่ายค่ารักษาพยาบาล 1,000 บาท", ActionType = CardActionType.PayMoney, Value = 1000 },
                new CardConfig { Deck = CardDeckType.CommunityChest, Title = "วันเกิดของคุณ!", Description = "รับของขวัญจากผู้เล่นทุกคนคนละ 500 บาท", ActionType = CardActionType.CollectFromAllPlayers, Value = 500 },
                new CardConfig { Deck = CardDeckType.CommunityChest, Title = "บัตรออกจากคุกฟรี", Description = "เก็บไว้ใช้ตอนติดคุกได้ 1 ครั้ง", ActionType = CardActionType.GetOutOfJailFree },
                new CardConfig { Deck = CardDeckType.CommunityChest, Title = "เข้าคุกทันที!", Description = "ไปเข้าคุกโดยไม่ได้รับเงินผ่านจุดเริ่มต้น", ActionType = CardActionType.GoToJail },
                new CardConfig { Deck = CardDeckType.CommunityChest, Title = "ขายหุ้นได้กำไร", Description = "รับเงิน 1,200 บาท", ActionType = CardActionType.GainMoney, Value = 1200 },
                new CardConfig { Deck = CardDeckType.CommunityChest, Title = "ค่าบำรุงถนน", Description = "จ่ายค่าบำรุงบ้านหลังละ 400 บาท โรงแรมหลังละ 1,150 บาท", ActionType = CardActionType.RepairsPerHouseAndHotel, Value = 400, SecondaryValue = 1150 }
            };
        }
    }
}
