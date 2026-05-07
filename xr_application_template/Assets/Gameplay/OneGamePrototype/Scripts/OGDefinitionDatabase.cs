using System;
using System.Collections.Generic;
using UnityEngine;

namespace OneGamePrototype {

    [CreateAssetMenu(menuName = "OneGame/Data/Definition Database", fileName = "OG_DefinitionDatabase")]
    public class OGDefinitionDatabase : ScriptableObject {
        public List<OGItemDefinition> items = new List<OGItemDefinition>();
        public List<OGQuestDefinition> quests = new List<OGQuestDefinition>();
        public List<OGRecipeDefinition> recipes = new List<OGRecipeDefinition>();
        public List<OGResourceNodeDefinition> resourceNodes = new List<OGResourceNodeDefinition>();
        public List<OGWeaponDefinition> weapons = new List<OGWeaponDefinition>();
        public List<OGEnemyDefinition> enemies = new List<OGEnemyDefinition>();
        public List<OGItemStackDefinition> starterItems = new List<OGItemStackDefinition>();

        Dictionary<string, OGItemDefinition> itemIndex;
        Dictionary<string, OGQuestDefinition> questIndex;
        Dictionary<string, OGRecipeDefinition> recipeIndex;
        Dictionary<string, OGWeaponDefinition> weaponIndex;
        Dictionary<string, OGEnemyDefinition> enemyIndex;

        void OnEnable() {
            ClearIndexes();
        }

        void OnValidate() {
            ClearIndexes();
        }

        public OGItemDefinition FindItem(string itemId) {
            EnsureIndexes();
            if (string.IsNullOrEmpty(itemId)) {
                return null;
            }

            OGItemDefinition item;
            return itemIndex.TryGetValue(itemId, out item) ? item : null;
        }

        public OGQuestDefinition FindQuest(string questId) {
            EnsureIndexes();
            if (string.IsNullOrEmpty(questId)) {
                return null;
            }

            OGQuestDefinition quest;
            return questIndex.TryGetValue(questId, out quest) ? quest : null;
        }

        public OGRecipeDefinition FindRecipe(string recipeId) {
            EnsureIndexes();
            if (string.IsNullOrEmpty(recipeId)) {
                return null;
            }

            OGRecipeDefinition recipe;
            return recipeIndex.TryGetValue(recipeId, out recipe) ? recipe : null;
        }

        public OGRecipeDefinition FindRecipeForStationAndOutput(string stationType, string outputItemId) {
            if (recipes == null || string.IsNullOrEmpty(outputItemId)) {
                return null;
            }

            for (int i = 0; i < recipes.Count; i++) {
                var recipe = recipes[i];
                if (recipe == null || recipe.outputItemId != outputItemId) {
                    continue;
                }

                if (string.IsNullOrEmpty(stationType) || string.IsNullOrEmpty(recipe.stationType) || recipe.stationType == stationType) {
                    return recipe;
                }
            }

            return null;
        }

        public OGWeaponDefinition FindWeapon(string weaponId) {
            EnsureIndexes();
            if (string.IsNullOrEmpty(weaponId)) {
                return null;
            }

            OGWeaponDefinition weapon;
            return weaponIndex.TryGetValue(weaponId, out weapon) ? weapon : null;
        }

        public OGEnemyDefinition FindEnemy(string enemyId) {
            EnsureIndexes();
            if (string.IsNullOrEmpty(enemyId)) {
                return null;
            }

            OGEnemyDefinition enemy;
            return enemyIndex.TryGetValue(enemyId, out enemy) ? enemy : null;
        }

        void ClearIndexes() {
            itemIndex = null;
            questIndex = null;
            recipeIndex = null;
            weaponIndex = null;
            enemyIndex = null;
        }

        void EnsureIndexes() {
            if (itemIndex != null && questIndex != null && recipeIndex != null && weaponIndex != null && enemyIndex != null) {
                return;
            }

            itemIndex = new Dictionary<string, OGItemDefinition>(StringComparer.OrdinalIgnoreCase);
            questIndex = new Dictionary<string, OGQuestDefinition>(StringComparer.OrdinalIgnoreCase);
            recipeIndex = new Dictionary<string, OGRecipeDefinition>(StringComparer.OrdinalIgnoreCase);
            weaponIndex = new Dictionary<string, OGWeaponDefinition>(StringComparer.OrdinalIgnoreCase);
            enemyIndex = new Dictionary<string, OGEnemyDefinition>(StringComparer.OrdinalIgnoreCase);

            IndexItems();
            IndexQuests();
            IndexRecipes();
            IndexWeapons();
            IndexEnemies();
        }

        void IndexItems() {
            if (items == null) {
                return;
            }

            for (int i = 0; i < items.Count; i++) {
                var item = items[i];
                if (item == null || string.IsNullOrEmpty(item.itemId)) {
                    continue;
                }

                itemIndex[item.itemId] = item;
            }
        }

        void IndexQuests() {
            if (quests == null) {
                return;
            }

            for (int i = 0; i < quests.Count; i++) {
                var quest = quests[i];
                if (quest == null || string.IsNullOrEmpty(quest.questId)) {
                    continue;
                }

                questIndex[quest.questId] = quest;
            }
        }

        void IndexRecipes() {
            if (recipes == null) {
                return;
            }

            for (int i = 0; i < recipes.Count; i++) {
                var recipe = recipes[i];
                if (recipe == null || string.IsNullOrEmpty(recipe.recipeId)) {
                    continue;
                }

                recipeIndex[recipe.recipeId] = recipe;
            }
        }

        void IndexWeapons() {
            if (weapons == null) {
                return;
            }

            for (int i = 0; i < weapons.Count; i++) {
                var weapon = weapons[i];
                if (weapon == null || string.IsNullOrEmpty(weapon.weaponId)) {
                    continue;
                }

                weaponIndex[weapon.weaponId] = weapon;
            }
        }

        void IndexEnemies() {
            if (enemies == null) {
                return;
            }

            for (int i = 0; i < enemies.Count; i++) {
                var enemy = enemies[i];
                if (enemy == null || string.IsNullOrEmpty(enemy.enemyId)) {
                    continue;
                }

                enemyIndex[enemy.enemyId] = enemy;
            }
        }
    }
}
