using UnityEngine;

namespace OneGamePrototype {

    public static class OGDefinitionCatalog {
        public const string DatabaseResourcePath = "OneGame/OG_DefinitionDatabase";

        static OGDefinitionDatabase database;
        static bool searchedDatabase;

        public static OGDefinitionDatabase Database {
            get {
                if (!searchedDatabase) {
                    database = Resources.Load<OGDefinitionDatabase>(DatabaseResourcePath);
                    searchedDatabase = true;
                }

                return database;
            }
            set {
                database = value;
                searchedDatabase = true;
            }
        }

        public static OGItemDefinition FindItem(string itemId) {
            return Database == null ? null : Database.FindItem(itemId);
        }

        public static OGQuestDefinition FindQuest(string questId) {
            return Database == null ? null : Database.FindQuest(questId);
        }

        public static OGRecipeDefinition FindRecipe(string recipeId) {
            return Database == null ? null : Database.FindRecipe(recipeId);
        }

        public static OGRecipeDefinition FindRecipeForStationAndOutput(string stationType, string outputItemId) {
            return Database == null ? null : Database.FindRecipeForStationAndOutput(stationType, outputItemId);
        }

        public static OGWeaponDefinition FindWeapon(string weaponId) {
            return Database == null ? null : Database.FindWeapon(weaponId);
        }

        public static OGEnemyDefinition FindEnemy(string enemyId) {
            return Database == null ? null : Database.FindEnemy(enemyId);
        }

        public static string ItemNameOrNull(string itemId) {
            var item = FindItem(itemId);
            if (item == null || string.IsNullOrEmpty(item.displayName)) {
                return null;
            }

            return item.displayName;
        }

        public static string QuestNameOrNull(string questId) {
            var quest = FindQuest(questId);
            if (quest == null || string.IsNullOrEmpty(quest.displayName)) {
                return null;
            }

            return quest.displayName;
        }

        public static int ItemMaxStack(string itemId, int fallback) {
            var item = FindItem(itemId);
            if (item == null || item.maxStack <= 0) {
                return Mathf.Max(1, fallback);
            }

            return Mathf.Max(1, item.maxStack);
        }

        public static bool HasStarterItems {
            get {
                return Database != null && Database.starterItems != null && Database.starterItems.Count > 0;
            }
        }

        public static void ResetCache() {
            database = null;
            searchedDatabase = false;
        }
    }
}
