namespace OneGamePrototype {

    public static class OGTextCatalog {
        public static string ItemName(string itemId) {
            string configuredName = OGDefinitionCatalog.ItemNameOrNull(itemId);
            if (!string.IsNullOrEmpty(configuredName)) {
                return configuredName;
            }

            switch (itemId) {
                case "food_berry": return "浆果食物";
                case "water_flask": return "水壶";
                case "contract_stone": return "契约石";
                case "wood": return "木材";
                case "stone": return "石头";
                case "herb": return "草药";
                case "arrow_basic": return "基础箭矢";
                case "bullet_basic": return "基础子弹";
                case "potion_minor": return "小型药剂";
                case "ore_blackstone": return "黑石矿";
                case "ingot_blackstone": return "黑石锭";
                case "spider_silk": return "蛛丝";
                case "wolf_fang": return "狼牙";
                case "monster_material": return "怪物材料";
                case "anchor_fragment_record": return "锚点残片记录";
                case "simple_tool": return "简易工具";
                case "farm_blueprint": return "基础农田图纸";
                case "pen_blueprint": return "基础畜栏图纸";
                case "seed_turnip": return "萝卜种子";
                case "seed_wheat": return "小麦种子";
                case "feed_basic": return "基础饲料包";
                case "bandage_basic": return "粗制绷带";
                case "torch_basic": return "火把";
                case "map_forest_edge": return "林口地图";
                case "antidote_basic": return "初级解毒药";
                case "coal_small": return "煤炭小包";
                case "sword": return "新手长剑";
                case "axe": return "生活斧";
                case "hammer": return "铁头短锤";
                case "pickaxe": return "采矿镐";
                case "pick": return "采矿镐";
                case "hoe": return "农用锄";
                case "sickle": return "采集镰刀";
                case "fishing_rod": return "简易鱼竿";
                case "repair_hammer": return "修理锤";
                case "spear": return "木柄长矛";
                case "knife": return "猎人短刀";
                case "bow": return "练习木弓";
                case "shield": return "旧木盾";
                case "gun": return "老旧短枪";
                case "staff": return "学徒法杖";
                default: return string.IsNullOrEmpty(itemId) ? "未知物品" : itemId;
            }
        }

        public static string QuestName(string questId) {
            string configuredName = OGDefinitionCatalog.QuestNameOrNull(questId);
            if (!string.IsNullOrEmpty(configuredName)) {
                return configuredName;
            }

            switch (questId) {
                case "tutorial_start": return "初始教学";
                case "village_register": return "开拓者登记";
                case "forest_entry": return "晨风森林入口调查";
                case "mine_entry": return "黑石矿道入口调查";
                case "trade_dummy": return "交易假人测试";
                case "daily_gathering": return "日常采集委托";
                case "crack_event": return "裂纹稳定委托";
                case "adventure_group_create": return "冒险团模拟登记";
                case "pet_first_companion": return "第一只伙伴宠物";
                case "tutorial_movement": return "基础移动教学";
                case "tutorial_backpack": return "背包教学";
                case "tutorial_survival": return "生存状态教学";
                case "tutorial_tool": return "工具试用";
                case "tutorial_weapon": return "武器试用";
                case "tutorial_sim_battle": return "模拟入侵战";
                case "tutorial_world_image": return "世界观影像";
                case "home_anchor": return "确认家园锚点";
                case "home_first_day": return "我的第一天";
                case "home_storage": return "第一次存储";
                case "home_light_build": return "轻建设整理";
                case "commission_register": return "开拓者登记";
                case "commission_durability": return "耐久检查";
                case "commission_first_trade": return "第一次交易";
                case "commission_farm_prepare": return "农田准备";
                case "commission_pen_repair": return "畜栏修补";
                case "commission_wood_supply": return "村庄木材补给";
                case "commission_stone_supply": return "石材收集";
                case "commission_herb_supply": return "药铺需要草药";
                case "commission_forest_scout": return "调查森林入口";
                case "commission_spider_web": return "清理林口蛛网";
                default: return string.IsNullOrEmpty(questId) ? "未知任务" : questId;
            }
        }
    }
}
