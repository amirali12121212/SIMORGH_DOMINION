#!/usr/bin/env python3
"""Static checks for Unity project wiring. This does not replace a Unity compile."""
from __future__ import annotations

import json
import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]


def read_text(relative: str) -> str:
    path = ROOT / relative
    if not path.is_file():
        raise FileNotFoundError(relative)
    return path.read_text(encoding="utf-8")


def load_json(relative: str) -> dict:
    return json.loads(read_text(relative))


def main() -> int:
    errors: list[str] = []
    checks = 0

    def check(condition: bool, message: str) -> None:
        nonlocal checks
        checks += 1
        if not condition:
            errors.append(message)

    # Reproducible Unity package graph.
    manifest = load_json("Packages/manifest.json")
    deps = manifest.get("dependencies", {})
    check(deps.get("com.unity.textmeshpro") == "3.0.6", "TextMeshPro package pin is missing or unexpected")
    check(deps.get("com.unity.ugui") == "2.0.0", "uGUI package pin is missing or unexpected")
    check(deps.get("com.unity.test-framework") == "1.4.5", "Unity Test Framework package pin is missing or unexpected")
    check("com.nosuchstudio.rtltmpro" in deps and deps["com.nosuchstudio.rtltmpro"].endswith("#v4.0.0"), "Unity 6 RTLTMPro v4.0.0 package pin is missing or unexpected")

    runtime_asm = load_json("Assets/Scripts/SimorghDominion.Runtime.asmdef")
    check(runtime_asm.get("name") == "SimorghDominion.Runtime", "Runtime assembly name is incorrect")
    check("Unity.TextMeshPro" in runtime_asm.get("references", []), "Runtime assembly must reference TextMeshPro")
    check("RTLTMPro" in runtime_asm.get("references", []), "Runtime assembly must reference RTLTMPro")
    check("UnityEngine.UI" in runtime_asm.get("references", []), "Runtime assembly must reference uGUI")

    test_asm = load_json("Assets/Tests/EditMode/SimorghDominion.EditModeTests.asmdef")
    check("SimorghDominion.Runtime" in test_asm.get("references", []), "EditMode tests must reference runtime assembly")
    check("TestAssemblies" in test_asm.get("optionalUnityReferences", []), "EditMode tests must opt into Unity Test Assemblies")
    check(test_asm.get("includePlatforms") == ["Editor"], "EditMode test assembly must be Editor-only")

    # Exact editor version pinned by the project.
    project_version = read_text("ProjectSettings/ProjectVersion.txt")
    check("m_EditorVersion: 6000.0.28f1" in project_version, "Unity editor version must remain 6000.0.28f1")

    # Known source-level blockers caught during repository review.
    content_cs = read_text("Assets/Scripts/Game/Data/GameContent.cs")
    check(not re.search(r"\[Serializable\]\s*\[Serializable\]", content_cs), "Duplicate Serializable attribute found")

    launcher = read_text("Assets/Editor/GameLauncherSceneBuilder.cs")
    check('titleText.text = title;' in launcher, "Launcher title text assignment is missing")
    check('var titleGo = Panel("Title");' in launcher, "Launcher title GameObject must not shadow the title parameter")
    check("UnityEventTools.AddPersistentListener(button.onClick, bootstrapper.Begin);" in launcher, "Launcher start button is not wired")
    check("StandaloneInputModule" in launcher, "Launcher scene has no UI input module")

    scene_builder = read_text("Assets/Editor/GameSceneBuilder.cs")
    check("StandaloneInputModule" in scene_builder, "Main game scene has no UI input module")
    check("GridLayoutGroup.Corner.LowerRight" in scene_builder, "Main navigation is not configured for RTL order")

    shop_builder = read_text("Assets/Editor/ShopSceneBuilder.cs")
    check("AddComponent<RTLTextMeshPro>()" in shop_builder, "Shop scene text must use RTLTextMeshPro")
    check("StoreDeferredView" in shop_builder, "Shop scene must use the deferred offline view")
    check("BazaarIapManager" not in shop_builder, "Deferred shop builder must not instantiate the Bazaar SDK")
    check("StandaloneInputModule" in shop_builder, "Shop scene has no UI input module")
    check("AddComponent<Mask2D>" not in shop_builder, "Unsupported Mask2D component remains in shop builder")

    # The billing implementation is deliberately out of the default compile.
    gated_paths = [
        "Assets/Scripts/IAP/BazaarIapManager.cs",
        "Assets/Scripts/IAP/IBazaarBridge.cs",
        "Assets/Scripts/IAP/PurchaseExecutor.cs",
        "Assets/Scripts/Store/StoreController.cs",
        "Assets/Scripts/Store/StoreScreenView.cs",
        "Assets/Tests/EditMode/PurchaseFlowTests.cs",
        "Assets/Tests/EditMode/StoreSystemTests.cs",
    ]
    for relative in gated_paths:
        source = read_text(relative)
        check(source.startswith("#if SIMORGH_BAZAAR_IAP"), f"{relative} must be gated by SIMORGH_BAZAAR_IAP")

    store_view = read_text("Assets/Scripts/Store/StoreDeferredView.cs")
    check("SceneManager.LoadScene(\"GameScene\"" in store_view, "Deferred shop must return to GameScene")
    art_importer = read_text("Assets/Editor/SimorghArtImporter.cs")
    check("TextureImporterType.Sprite" in art_importer, "Art importer must mark PNG assets as Sprites")
    check("TextureImporterCompression.Compressed" in art_importer, "Art importer must use compressed textures")

    game_state = read_text("Assets/Scripts/Game/GameState.cs")
    check("private const int CurrentVersion = 4;" in game_state, "Game save schema must be version 4")
    check("public bool initialized = false;" in game_state, "Save data must track first-install initialization")
    check("public static void InitializeNewGameFromEconomy" in game_state, "First-install initializer is missing")
    check("Data.initialized = true;" in game_state, "First-install initializer must mark the save initialized")

    game_manager = read_text("Assets/Scripts/Game/GameManager.cs")
    check("[DefaultExecutionOrder(-100)]" in game_manager, "GameManager must initialize before the UI director")
    check("GameState.InitializeNewGameFromEconomy(Runtime.Economy);" in game_manager, "GameManager must seed a clean install after content validation")

    runtime_view = read_text("Assets/Scripts/Game/UI/GameSceneRuntimeView.cs")
    check("GameManager" in runtime_view and "RenderKingdom" in runtime_view, "Runtime game UI must bind to the game manager and kingdom controller")
    check("_manager.Hub.Army.Train" in runtime_view, "Army UI must invoke the train action")
    check("_manager.Hub.Heroes.Recruit" in runtime_view, "Hero UI must invoke the recruit action")
    check("_manager.Hub.LevelMap.TryCompleteStage" in runtime_view, "Campaign UI must invoke the battle resolver")
    check("controller.Claim(vm.Id)" in runtime_view, "Objective UI must expose one-time reward claims")
    check("RTLTextMeshPro" in runtime_view and "text.Farsi = true;" in runtime_view, "Runtime UI must use Persian RTL text shaping")

    check("using RTLTMPro;" in scene_builder and "AddComponent<RTLTextMeshPro>()" in scene_builder, "Game scene labels must use RTLTextMeshPro")
    check("GameSceneRuntimeView" in scene_builder, "Generated GameScene must attach the runtime UI adapter")
    check("AssignArtSprites(runtimeView)" in scene_builder, "Generated GameScene must assign imported art sprites")

    launcher = read_text("Assets/Editor/GameLauncherSceneBuilder.cs")
    check("AddComponent<RTLTextMeshPro>()" in launcher, "Launcher scene text must use RTLTextMeshPro")


    # Editor-generated Persian labels must use the RTL subclass, not base TextMeshProUGUI.
    check('var labelText = label.AddComponent<RTLTextMeshPro>();' in launcher, "Launcher button label must use RTLTextMeshPro")
    shop_builder = read_text("Assets/Editor/ShopSceneBuilder.cs")
    check('var noticeText = noticeTextGo.AddComponent<RTLTextMeshPro>();' in shop_builder, "Shop notice must use RTLTextMeshPro")
    check('var backLabel = backLabelGo.AddComponent<RTLTextMeshPro>();' in shop_builder, "Shop return label must use RTLTextMeshPro")
    prefab_builder = read_text("Assets/Editor/GamePrefabFactory.cs")
    check("using RTLTMPro;" in prefab_builder and "AddComponent<RTLTextMeshPro>()" in prefab_builder, "Generated prefab labels must use RTLTextMeshPro")

    # The one-click preparation pipeline must generate all project assets before Android configuration.
    font_builder = read_text("Assets/Editor/PersianFontAssetBuilder.cs")
    check("v33.003" in font_builder and "Vazirmatn-Regular.ttf" in font_builder, "Persian font source must be pinned to the Vazirmatn release")
    check("SIL OPEN FONT LICENSE" in font_builder and '"Assets/StreamingAssets"' in font_builder and '"/Vazirmatn-OFL.txt"' in font_builder, "Vazirmatn license must be verified and packaged")
    check("TMP_FontAsset.CreateFontAsset" in font_builder and "TryAddCharacters" in font_builder, "Persian TMP SDF font generation is not wired")

    preparation = read_text("Assets/Editor/SimorghProjectPreparation.cs")
    for required in ("GamePrefabFactory.BuildInternal(false)", "GameSceneBuilder.BuildInternal(false)",
                     "GameLauncherSceneBuilder.BuildInternal(false)", "ShopSceneBuilder.BuildInternal(false)",
                     "AndroidBuildConfigurator.ConfigureInternal(false)", "ValidatePreparedProject"):
        check(required in preparation, f"One-click preparation pipeline missing: {required}")
    check("Prepare Complete Project (Before APK Build)" in preparation, "One-click preparation menu item is missing")
    check("PrepareForAndroidBuildBatchmode" in preparation, "Batch-mode preparation entry point is missing")

    android_config = read_text("Assets/Editor/AndroidBuildConfigurator.cs")
    check("EditorBuildSettings.scenes = buildScenes;" in android_config, "Android configurator must register generated scenes")
    check("AndroidSdkVersions.AndroidApiLevel26" in android_config, "Android minimum API must be 26 or higher for Unity 6")
    check("AndroidSdkVersions.AndroidApiLevel35" in android_config, "Android target API must be the supported API 35 for this Unity version")
    check("AndroidArchitecture.ARM64" in android_config, "Android build must target ARM64")
    check("ScriptingImplementation.IL2CPP" in android_config, "Android build must use IL2CPP")
    check("IAP Deferred" in android_config, "Android configuration menu must make deferred IAP explicit")
    check("com.amirali12121212.simorghdominion" in android_config, "Android default application identifier is missing")
    check("PlayerSettings.SetApplicationIdentifier" in android_config, "Android application identifier must be set")

    # No unsupported type typo should remain in editor code.
    for source_path in (ROOT / "Assets/Editor").rglob("*.cs"):
        source = source_path.read_text(encoding="utf-8")
        check("AddComponent<Mask2D>" not in source, f"Unsupported Mask2D symbol found in {source_path.relative_to(ROOT)}")

    if errors:
        print(f"PROJECT VALIDATION FAILED ({len(errors)} issue(s), {checks} checks)")
        for error in errors:
            print(f" - {error}")
        return 1

    print(f"PROJECT VALIDATION PASS ({checks} static checks)")
    print("Note: this is static validation only; Unity compilation, EditMode execution, scene generation and APK build are not performed by this script.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
