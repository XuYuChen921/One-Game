#!/usr/bin/env bash
set -euo pipefail

# OneGame Unity 托管入口。
# 目标：让 Codex 可以稳定执行 Unity 批处理任务、检查生成结果和扫描日志。

ROOT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
UNITY_PROJECT="${UNITY_PROJECT:-$ROOT_DIR/xr_application_template}"
UNITY_BIN="${UNITY_BIN:-/Applications/Unity/Hub/Editor/2022.3.62f2-arm64/Unity.app/Contents/MacOS/Unity}"
LOG_DIR="$UNITY_PROJECT/Logs"
LOCK_DIR="$UNITY_PROJECT/Temp/onegame_unity_managed.lock"

mkdir -p "$LOG_DIR"

usage() {
  cat <<'USAGE'
Usage:
  Tools/UnityOps/unity_managed.sh generate-greybox
  Tools/UnityOps/unity_managed.sh validate-greybox
  Tools/UnityOps/unity_managed.sh validate-route
  Tools/UnityOps/unity_managed.sh validate-runtime-smoke
  Tools/UnityOps/unity_managed.sh generate-definition-database
  Tools/UnityOps/unity_managed.sh generate-bng-weapon-test
  Tools/UnityOps/unity_managed.sh validate-bng-weapon-test
  Tools/UnityOps/unity_managed.sh install-bng-tutorial-weapons
  Tools/UnityOps/unity_managed.sh validate-bng-tutorial-weapons
  Tools/UnityOps/unity_managed.sh editor-validate-greybox
  Tools/UnityOps/unity_managed.sh editor-generate-greybox
  Tools/UnityOps/unity_managed.sh editor-generate-and-validate-greybox
  Tools/UnityOps/unity_managed.sh editor-normalize-colliders
  Tools/UnityOps/unity_managed.sh editor-normalize-and-validate-colliders
  Tools/UnityOps/unity_managed.sh editor-protect-bng-colliders
  Tools/UnityOps/unity_managed.sh editor-validate-route
  Tools/UnityOps/unity_managed.sh editor-validate-runtime-smoke
  Tools/UnityOps/unity_managed.sh editor-generate-bng-weapon-test
  Tools/UnityOps/unity_managed.sh editor-validate-bng-weapon-test
  Tools/UnityOps/unity_managed.sh editor-generate-and-validate-bng-weapon-test
  Tools/UnityOps/unity_managed.sh editor-install-bng-tutorial-weapons
  Tools/UnityOps/unity_managed.sh editor-validate-bng-tutorial-weapons
  Tools/UnityOps/unity_managed.sh editor-install-and-validate-bng-tutorial-weapons
  Tools/UnityOps/unity_managed.sh editor-install-body-slot-authoring
  Tools/UnityOps/unity_managed.sh editor-validate-body-slot-authoring
  Tools/UnityOps/unity_managed.sh editor-install-and-validate-body-slot-authoring
  Tools/UnityOps/unity_managed.sh editor-validate-ui-preview
  Tools/UnityOps/unity_managed.sh editor-validate-all-greybox
  Tools/UnityOps/unity_managed.sh request-editor-test <action>
  Tools/UnityOps/unity_managed.sh reimport-ui-art
  Tools/UnityOps/unity_managed.sh generate-ui-preview
  Tools/UnityOps/unity_managed.sh validate-ui-preview
  Tools/UnityOps/unity_managed.sh check-ui-art
  Tools/UnityOps/unity_managed.sh check-greybox
  Tools/UnityOps/unity_managed.sh check-bng-weapon-test
  Tools/UnityOps/unity_managed.sh check-bng-tutorial-weapons
  Tools/UnityOps/unity_managed.sh scan-log [log-file]

Environment:
  UNITY_BIN      Override Unity executable path.
  UNITY_PROJECT  Override Unity project path.

Notes:
  - Close the same Unity project before batchmode actions.
  - Use editor-* actions while this Unity project is already open.
  - This script does not delete user art or source files.
USAGE
}

require_unity() {
  if [[ ! -x "$UNITY_BIN" ]]; then
    echo "Unity executable not found: $UNITY_BIN" >&2
    exit 2
  fi
  if [[ ! -d "$UNITY_PROJECT/Assets" ]]; then
    echo "Unity project not found or invalid: $UNITY_PROJECT" >&2
    exit 2
  fi
}

run_batch_method() {
  local method="$1"
  local log_file="$2"

  require_unity
  mkdir -p "$(dirname "$LOCK_DIR")"
  if ! mkdir "$LOCK_DIR" 2>/dev/null; then
    echo "Another Unity managed batch task is already running for this project." >&2
    echo "Lock: $LOCK_DIR" >&2
    exit 2
  fi

  set +e
  "$UNITY_BIN" \
    -batchmode \
    -quit \
    -projectPath "$UNITY_PROJECT" \
    -executeMethod "$method" \
    -logFile "$log_file"
  local status=$?
  set -e

  rmdir "$LOCK_DIR" 2>/dev/null || true
  return "$status"
}

scan_log() {
  local log_file="${1:-$LOG_DIR/onegame_greybox_generate.log}"

  if [[ ! -f "$log_file" ]]; then
    echo "Log file not found: $log_file" >&2
    exit 2
  fi

  echo "== Success markers =="
  rg -n "OneGame 1.0 greybox generated|OneGame greybox validation passed|OneGame route validation passed|OneGame runtime smoke validation passed|OneGame definition database generated|OneGame BNG weapon quick test scene generated|OneGame BNG weapon quick test validation passed|OneGame BNG tutorial weapons installed|OneGame BNG tutorial weapon validation passed|OneGame UI art sprites reimported|OneGame UI preview scene and P0 prefabs generated|OneGame UI prototype validation passed|Exiting batchmode successfully" "$log_file" || true

  echo
  echo "== Error scan =="
  if rg -n "^.*(error CS|Compilation failed|Build failed|Fatal error|Unhandled Exception|MissingMethodException|NullReferenceException|ArgumentException|threw exception).*$" "$log_file"; then
    echo "Potential Unity errors found." >&2
    exit 1
  fi

  echo "No fatal Unity errors matched."
}

check_greybox() {
  local base="$UNITY_PROJECT/Assets/Gameplay/OneGamePrototype"
  local scenes="$base/Scenes"
  local materials="$base/Materials"
  local prefabs="$base/Prefabs"
  local report="$base/Data/OG_GreyboxLayoutReport.md"
  local build_settings="$UNITY_PROJECT/ProjectSettings/EditorBuildSettings.asset"

  echo "== Asset counts =="
  echo "Scenes:    $(find "$scenes" -name '*.unity' 2>/dev/null | wc -l | tr -d ' ')"
  echo "Materials: $(find "$materials" -name '*.mat' 2>/dev/null | wc -l | tr -d ' ')"
  echo "Prefabs:   $(find "$prefabs" -name '*.prefab' 2>/dev/null | wc -l | tr -d ' ')"

  echo
  echo "== Layout report =="
  test -f "$report"
  wc -l "$report"

  echo
  echo "== Build Settings scenes =="
  rg -n "OG_00_TutorialTraining|OG_01_HomeMeadow|OG_02_NewbieVillage|OG_03_DawnwindForest|OG_04_BlackstoneMine|OG_Dungeon_SpiderCave|OG_Dungeon_WolfDen|OG_Dungeon_GuardianOutpost|OG_Dungeon_BlackstoneDeep" "$build_settings"

  echo
  echo "== Scene structure sample =="
  rg -n "OG_SceneRoot|OG_Runtime|targetSceneName" "$scenes" | head -80
}

check_ui_art() {
  local base="$UNITY_PROJECT/Assets/Gameplay/OneGamePrototype/UIArt"
  local manifest="$base/Data/OG_UIArtManifest.json"

  echo "== UI Art counts =="
  echo "Core PNGs:    $(find "$base/Generated/Core" -name '*.png' 2>/dev/null | wc -l | tr -d ' ')"
  echo "Icon PNGs:    $(find "$base/Generated/Icons" -name '*.png' 2>/dev/null | wc -l | tr -d ' ')"
  echo "Mockup PNGs:  $(find "$base/Generated/Mockups" -name '*.png' 2>/dev/null | wc -l | tr -d ' ')"
  echo "P0 PNGs:      $(find "$base/Generated/P0" -name '*.png' 2>/dev/null | wc -l | tr -d ' ')"
  echo "P0 Icon PNGs: $(find "$base/Generated/P0Icons" -name '*.png' 2>/dev/null | wc -l | tr -d ' ')"
  echo "P0 Mockups:   $(find "$base/Generated/P0Mockups" -name '*.png' 2>/dev/null | wc -l | tr -d ' ')"
  echo "Source PNGs:  $(find "$base/SourceSheets" -name '*.png' 2>/dev/null | wc -l | tr -d ' ')"

  echo
  echo "== UI Art manifest =="
  test -f "$manifest"
  wc -l "$manifest"
  if [[ -f "$base/Data/OG_UIArtP0Manifest.json" ]]; then
    wc -l "$base/Data/OG_UIArtP0Manifest.json"
  fi
}

check_ui_preview() {
  local base="$UNITY_PROJECT/Assets/Gameplay/OneGamePrototype"
  local prefab_dir="$base/UI/Prefabs"
  local scene_dir="$base/UI/Scenes"
  local report="$base/Data/OG_UIPrototypeReport.md"

  echo "== UI Preview counts =="
  echo "P0 Prefabs:     $(find "$prefab_dir" -name 'OG_UI_*.prefab' 2>/dev/null | wc -l | tr -d ' ')"
  echo "Preview scenes: $(find "$scene_dir" -name 'OG_UIArtPreview.unity' 2>/dev/null | wc -l | tr -d ' ')"

  echo
  echo "== UI Prototype report =="
  test -f "$report"
  wc -l "$report"

  echo
  echo "== UI Prefab sample =="
  find "$prefab_dir" -name 'OG_UI_*.prefab' 2>/dev/null | sort | head -20
}

check_bng_weapon_test() {
  local base="$UNITY_PROJECT/Assets/Gameplay/OneGamePrototype"
  local scene="$base/Scenes/OG_BNGWeaponQuickTest.unity"
  local report="$base/Data/OG_BNGWeaponQuickTestReport.md"

  echo "== BNG Weapon Quick Test =="
  test -f "$scene"
  echo "Scene: $scene"

  echo
  echo "== Report =="
  test -f "$report"
  wc -l "$report"

  echo
  echo "== Scene references =="
  rg -n "OGBNGWeaponAdapter|OGBNGDamageBridge|BNG Pistol|BNG Rifle|BNG Shotgun|BNG Katana|BNG Knife|OG_Target_" "$scene" | head -80 || true
}

check_bng_tutorial_weapons() {
  local base="$UNITY_PROJECT/Assets/Gameplay/OneGamePrototype"
  local scene="$base/Scenes/OG_00_TutorialTraining.unity"
  local report="$base/Data/OG_BNGTutorialWeaponsReport.md"

  echo "== BNG Tutorial Weapons =="
  test -f "$scene"
  echo "Scene: $scene"

  echo
  echo "== Report =="
  test -f "$report"
  wc -l "$report"

  echo
  echo "== Scene references =="
  rg -n "OG_Tutorial_BNGWeaponRack|OGBNGWeaponAdapter|OGBNGDamageBridge|BNG 手枪|BNG 步枪|BNG 霰弹枪|BNG 武士刀|BNG 短刀" "$scene" | head -120 || true
}

request_editor_test() {
  local test_action="$1"
  local timeout_seconds="${UNITY_EDITOR_TEST_TIMEOUT:-180}"
  local request_file="$UNITY_PROJECT/Temp/onegame_editor_test_request.json"
  local request_tmp_file
  local response_file="$UNITY_PROJECT/Temp/onegame_editor_test_response.json"
  local agent_log="$UNITY_PROJECT/Logs/onegame_editor_test_agent.log"
  local request_lock="$UNITY_PROJECT/Temp/onegame_editor_test_request.lock"
  local request_id

  mkdir -p "$UNITY_PROJECT/Temp" "$UNITY_PROJECT/Logs"
  local lock_start lock_now
  lock_start="$(date +%s)"
  while ! mkdir "$request_lock" 2>/dev/null; do
    lock_now="$(date +%s)"
    if (( lock_now - lock_start >= 30 )); then
      echo "Timed out waiting for editor test request lock: $request_lock" >&2
      return 1
    fi
    sleep 1
  done
  trap 'rmdir "$request_lock" 2>/dev/null || true' RETURN

  request_id="$(date +%Y%m%d%H%M%S)-$$"
  request_tmp_file="$UNITY_PROJECT/Temp/onegame_editor_test_request.$request_id.json.tmp"
  rm -f "$response_file"

  cat > "$request_tmp_file" <<REQUEST
{
  "id": "$request_id",
  "action": "$test_action",
  "createdAt": "$(date '+%Y-%m-%d %H:%M:%S')"
}
REQUEST
  mv "$request_tmp_file" "$request_file"

  echo "Editor test requested: $test_action"
  echo "Request: $request_file"
  echo "Waiting for Unity editor response, timeout ${timeout_seconds}s..."

  local start now
  start="$(date +%s)"
  while true; do
    if [[ -f "$response_file" ]] && rg -q "\"id\": \"$request_id\"" "$response_file"; then
      echo
      echo "== Editor response =="
      cat "$response_file"
      echo
      echo
      echo "== Editor agent log tail =="
      if [[ -f "$agent_log" ]]; then
        tail -20 "$agent_log"
      else
        echo "Agent log not found yet: $agent_log"
      fi

      if rg -q "\"status\": \"passed\"" "$response_file"; then
        rmdir "$request_lock" 2>/dev/null || true
        return 0
      fi

      rmdir "$request_lock" 2>/dev/null || true
      return 1
    fi

    now="$(date +%s)"
    if (( now - start >= timeout_seconds )); then
      echo "Timed out waiting for Unity editor test response." >&2
      echo "Make sure the project is open in Unity and scripts have finished compiling." >&2
      echo "Request left at: $request_file" >&2
      rmdir "$request_lock" 2>/dev/null || true
      return 1
    fi

    sleep 1
  done
}

action="${1:-}"

case "$action" in
  generate-greybox)
    run_batch_method \
      "OneGamePrototype.EditorTools.OGPrototypeWorldGenerator.GenerateGreybox" \
      "$LOG_DIR/onegame_greybox_generate.log"
    scan_log "$LOG_DIR/onegame_greybox_generate.log"
    check_greybox
    ;;
  validate-greybox)
    run_batch_method \
      "OneGamePrototype.EditorTools.OGPrototypeGreyboxValidator.ValidateGreyboxBatch" \
      "$LOG_DIR/onegame_greybox_validate.log"
    scan_log "$LOG_DIR/onegame_greybox_validate.log"
    test -f "$UNITY_PROJECT/Assets/Gameplay/OneGamePrototype/Data/OG_GreyboxValidationReport.md"
    wc -l "$UNITY_PROJECT/Assets/Gameplay/OneGamePrototype/Data/OG_GreyboxValidationReport.md"
    ;;
  validate-route)
    run_batch_method \
      "OneGamePrototype.EditorTools.OGPrototypeRouteValidator.ValidateRouteBatch" \
      "$LOG_DIR/onegame_route_validate.log"
    scan_log "$LOG_DIR/onegame_route_validate.log"
    test -f "$UNITY_PROJECT/Assets/Gameplay/OneGamePrototype/Data/OG_GreyboxRouteReport.md"
    wc -l "$UNITY_PROJECT/Assets/Gameplay/OneGamePrototype/Data/OG_GreyboxRouteReport.md"
    ;;
  validate-runtime-smoke)
    run_batch_method \
      "OneGamePrototype.EditorTools.OGPrototypeRuntimeSmokeValidator.ValidateRuntimeSmokeBatch" \
      "$LOG_DIR/onegame_runtime_smoke.log"
    scan_log "$LOG_DIR/onegame_runtime_smoke.log"
    test -f "$UNITY_PROJECT/Assets/Gameplay/OneGamePrototype/Data/OG_RuntimeSmokeReport.md"
    wc -l "$UNITY_PROJECT/Assets/Gameplay/OneGamePrototype/Data/OG_RuntimeSmokeReport.md"
    ;;
  generate-definition-database)
    run_batch_method \
      "OneGamePrototype.EditorTools.OGDefinitionDatabaseGenerator.GenerateDefaultDefinitionDatabaseBatch" \
      "$LOG_DIR/onegame_definition_database_generate.log"
    scan_log "$LOG_DIR/onegame_definition_database_generate.log"
    test -f "$UNITY_PROJECT/Assets/Gameplay/OneGamePrototype/Data/OG_DefinitionDatabaseReport.md"
    wc -l "$UNITY_PROJECT/Assets/Gameplay/OneGamePrototype/Data/OG_DefinitionDatabaseReport.md"
    ;;
  generate-bng-weapon-test)
    run_batch_method \
      "OneGamePrototype.EditorTools.OGBNGWeaponTestSceneBuilder.GenerateBNGWeaponQuickTestBatch" \
      "$LOG_DIR/onegame_bng_weapon_test_generate.log"
    scan_log "$LOG_DIR/onegame_bng_weapon_test_generate.log"
    check_bng_weapon_test
    ;;
  validate-bng-weapon-test)
    run_batch_method \
      "OneGamePrototype.EditorTools.OGBNGWeaponTestSceneBuilder.ValidateBNGWeaponQuickTestBatch" \
      "$LOG_DIR/onegame_bng_weapon_test_validate.log"
    scan_log "$LOG_DIR/onegame_bng_weapon_test_validate.log"
    check_bng_weapon_test
    ;;
  install-bng-tutorial-weapons)
    run_batch_method \
      "OneGamePrototype.EditorTools.OGBNGTutorialWeaponInstaller.InstallBNGWeaponsIntoTutorialBatch" \
      "$LOG_DIR/onegame_bng_tutorial_weapons_install.log"
    scan_log "$LOG_DIR/onegame_bng_tutorial_weapons_install.log"
    check_bng_tutorial_weapons
    ;;
  validate-bng-tutorial-weapons)
    run_batch_method \
      "OneGamePrototype.EditorTools.OGBNGTutorialWeaponInstaller.ValidateBNGTutorialWeaponsBatch" \
      "$LOG_DIR/onegame_bng_tutorial_weapons_validate.log"
    scan_log "$LOG_DIR/onegame_bng_tutorial_weapons_validate.log"
    check_bng_tutorial_weapons
    ;;
  editor-validate-greybox)
    request_editor_test "validate-greybox"
    ;;
  editor-generate-greybox)
    request_editor_test "generate-greybox"
    ;;
  editor-generate-and-validate-greybox)
    request_editor_test "generate-and-validate-greybox"
    ;;
  editor-normalize-colliders)
    request_editor_test "normalize-colliders"
    ;;
  editor-normalize-and-validate-colliders)
    request_editor_test "normalize-and-validate-colliders"
    ;;
  editor-protect-bng-colliders)
    request_editor_test "protect-bng-colliders"
    ;;
  editor-validate-route)
    request_editor_test "validate-route"
    ;;
  editor-validate-runtime-smoke)
    request_editor_test "validate-runtime-smoke"
    ;;
  editor-generate-bng-weapon-test)
    request_editor_test "generate-bng-weapon-test"
    ;;
  editor-validate-bng-weapon-test)
    request_editor_test "validate-bng-weapon-test"
    ;;
  editor-generate-and-validate-bng-weapon-test)
    request_editor_test "generate-and-validate-bng-weapon-test"
    ;;
  editor-install-bng-tutorial-weapons)
    request_editor_test "install-bng-tutorial-weapons"
    ;;
  editor-validate-bng-tutorial-weapons)
    request_editor_test "validate-bng-tutorial-weapons"
    ;;
  editor-install-and-validate-bng-tutorial-weapons)
    request_editor_test "install-and-validate-bng-tutorial-weapons"
    ;;
  editor-install-body-slot-authoring)
    request_editor_test "install-body-slot-authoring"
    ;;
  editor-validate-body-slot-authoring)
    request_editor_test "validate-body-slot-authoring"
    ;;
  editor-install-and-validate-body-slot-authoring)
    request_editor_test "install-and-validate-body-slot-authoring"
    ;;
  editor-validate-ui-preview)
    request_editor_test "validate-ui-preview"
    ;;
  editor-validate-all-greybox)
    request_editor_test "all-greybox"
    ;;
  request-editor-test)
    if [[ -z "${2:-}" ]]; then
      echo "Missing editor test action." >&2
      usage
      exit 2
    fi
    request_editor_test "$2"
    ;;
  reimport-ui-art)
    run_batch_method \
      "OneGamePrototype.EditorTools.OGUIArtImporter.ReimportUIArtSprites" \
      "$LOG_DIR/onegame_ui_art_reimport.log"
    scan_log "$LOG_DIR/onegame_ui_art_reimport.log"
    check_ui_art
    ;;
  generate-ui-preview)
    run_batch_method \
      "OneGamePrototype.EditorTools.OGUIPrototypeGenerator.GeneratePreviewAndPrefabsBatch" \
      "$LOG_DIR/onegame_ui_preview_generate.log"
    scan_log "$LOG_DIR/onegame_ui_preview_generate.log"
    check_ui_preview
    ;;
  validate-ui-preview)
    run_batch_method \
      "OneGamePrototype.EditorTools.OGUIPrototypeGenerator.ValidateUIPrototypeBatch" \
      "$LOG_DIR/onegame_ui_preview_validate.log"
    scan_log "$LOG_DIR/onegame_ui_preview_validate.log"
    check_ui_preview
    ;;
  check-ui-art)
    check_ui_art
    ;;
  check-greybox)
    check_greybox
    ;;
  check-bng-weapon-test)
    check_bng_weapon_test
    ;;
  check-bng-tutorial-weapons)
    check_bng_tutorial_weapons
    ;;
  scan-log)
    scan_log "${2:-$LOG_DIR/onegame_greybox_generate.log}"
    ;;
  ""|help|-h|--help)
    usage
    ;;
  *)
    echo "Unknown action: $action" >&2
    usage
    exit 2
    ;;
esac
