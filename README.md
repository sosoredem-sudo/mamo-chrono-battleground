# MAMO: CHRONO BATTLEGROUND

**Unity 2022.3 LTS | Universal Render Pipeline (URP) | C# 9.0 | Android 14+ (API 34) | ARM64 | Landscape | Offline Battle Royale**

- **Package Name:** `com.mamo.chronobattleground`
- **Target Architecture:** `ARM64` (`IL2CPP`)
- **Output Format:** `.apk` (`Builds/Android/MAMO_ChronoBattleground.apk`)

---

## حالة المشروع الحالية (بكل شفافية)

- **تم إنجازه بالكامل:**
  1. هيكل مشروع Unity 2022.3.42f1 LTS مع URP 14.0.11 وTextMeshPro وuGUI وAI Navigation.
  2. جميع أنظمة اللعب الـ 15 مكتوبة بـ C# نظيف (C# 9.0) ومنظمة مع فصل منطق النواة (`Assets/Scripts/Core/`) للاختبار المستقل.
  3. توليد 19 مجسم 3D ناعم غير مكعب (`.obj` مع Normals وUVs وLOD0/LOD1/LOD2) للأعداء (`ChronoBot`) والسلاح (`ChronoCarbine`) والساحة (`ChronoSpire`, `RuinedArchPillar`, `TacticalBarrier`, `HexPlatform`, `TacticalCrate`, `ArenaDomeWall`) والمقتنيات (`MedKitPod`, `AmmoCell`).
  4. مولّد تلقائي للمشاهد والأصول والـ Prefabs وURP عبر `Assets/Editor/BattleArenaSceneBuilder.cs`.
  5. إعدادات بناء Android 14 ARM64 APK عبر `Assets/Editor/AndroidBuildScript.cs`.
  6. مسار Cloud Build سحابي عبر GitHub Actions + GameCI (`.github/workflows/android-build.yml`).
  7. اختبارات وحدة (`Tests~/MamoCoreTests`) وفحص ترجمة C# 9.0 (`Tests~/UnityCompileCheck`).

- **لم يكتمل بعد (يحتاج مدخلاتك):**
  1. **ملف APK فعلي:** لم يُنشأ بعد لأن ترخيص Unity لم يُضف في أسرار GitHub (`UNITY_LICENSE`)، ومحرر Unity غير مثبت في بيئة التطوير السحابية.
  2. **نموذج شخصية MAMO الأصلي:** لم تُرفق صور أو ملف `.fbx`/`.glb` لـ MAMO بعد. لحين إرفاقها، يستخدم المشروع مجسمًا هولوغرافيًا محايدًا (`MAMO_HolographicRig_LOD0/LOD1`) دون أي مكعبات ودون استبدال MAMO بشخصية عشوائية. راجع [README_MAMO_MODEL.md](Assets/Characters/MAMO/README_MAMO_MODEL.md).

---

## الأنظمة الـ 15 المُنفَّذة

| # | النظام | الملفات الرئيسية |
|---|---|---|
| 1 | Third Person Controller | `Assets/Scripts/Player/ThirdPersonController.cs` |
| 2 | Smooth Follow Camera | `Assets/Scripts/Camera/SmoothFollowCamera.cs` |
| 3 | Mobile Joystick & Look Zone | `Assets/Scripts/UI/MobileJoystick.cs`, `TouchLookZone.cs`, `HoldButtonHandler.cs` |
| 4 | Aim and Shoot | `Assets/Scripts/Combat/WeaponController.cs`, `PooledProjectile.cs` |
| 5 | Reload and Ammunition | `Assets/Scripts/Core/WeaponLogic.cs`, `WeaponController.cs`, `PickupItem.cs` |
| 6 | Player Health | `Assets/Scripts/Core/HealthLogic.cs`, `Combat/DamageableActor.cs` |
| 7 | Enemy AI Navigation | `Assets/Scripts/AI/EnemyBotController.cs`, `BotSpawner.cs` |
| 8 | Enemy Shooting & Combat | `Assets/Scripts/Core/BotTacticsLogic.cs`, `AI/EnemyBotController.cs` |
| 9 | Chrono Power (Time Slow) | `Assets/Scripts/Core/ChronoPowerLogic.cs`, `Chrono/ChronoPowerController.cs` |
| 10 | Battle Arena & Shrinking Zone | `Assets/Editor/BattleArenaSceneBuilder.cs`, `Arena/ChronoZoneController.cs` |
| 11 | Offline Match System | `Assets/Scripts/Core/MatchLogic.cs`, `Bootstrap/MatchManager.cs` |
| 12 | Main Menu & Pause Menu | `Assets/Scripts/UI/MainMenuUI.cs`, `PauseMenuUI.cs` |
| 13 | Mobile Touch HUD | `Assets/Scripts/UI/GameHudUI.cs` |
| 14 | Local Save System | `Assets/Scripts/Core/SaveData.cs`, `Save/LocalSaveSystem.cs` |
| 15 | Mobile Graphics Settings | `Assets/Scripts/Core/GraphicsPresetConfig.cs`, `Settings/MobileGraphicsSettings.cs` |
| + | Object Pooling & Audio | `Pooling/ObjectPoolManager.cs`, `PoolBootstrap.cs`, `Audio/ProceduralAudioManager.cs` |

---

## طريقة استخراج APK حقيقي عبر GitHub Cloud Build (GameCI v4)

> **ملاحظة تقنية مهمة:** أوقفت GameCI أداة `.alf` القديمة (`unity-request-activation-file@v2`). وفق وثائق GameCI الرسمية الحالية (`https://game.ci/docs/github/activation`):

1. **لترخيص Unity Personal المجاني (مرة واحدة فقط):**
   - سجّل دخولك في **Unity Hub** على جهاز كمبيوتر وفعّل **Get a free personal license** لتوليد ملف `Unity_lic.ulf`.
   - انسخ محتوى `Unity_lic.ulf` من المسار:
     - Windows: `C:\ProgramData\Unity\Unity_lic.ulf`
     - macOS: `/Library/Application Support/Unity/Unity_lic.ulf`
     - Linux: `~/.local/share/unity3d/Unity/Unity_lic.ulf`
   - سجّل خروجك من Unity Hub بعد نسخ الملف حتى لا يُحجَز مقعد الترخيص.
2. افتح المستودع على GitHub → **Settings** → **Secrets and variables** → **Actions** وأضف الأسرار التالية:
   - **Unity Personal:** `UNITY_LICENSE` (محتوى `Unity_lic.ulf`) + `UNITY_EMAIL` + `UNITY_PASSWORD`.
   - **Unity Plus/Pro:** `UNITY_SERIAL` + `UNITY_EMAIL` + `UNITY_PASSWORD`.
3. افتح تبويب **Actions** → اختر **Build MAMO Android 14 ARM64 APK (GameCI)** → اضغط **Run workflow**.
4. عند اكتمال البناء، نزّل **`MAMO_ChronoBattleground_Android14_ARM64_APK`** وثبّت ملف `.apk` مباشرة على Android 14.

---

## إضافة نموذج شخصية MAMO الأصلي

ضع نموذج `.fbx` البشري (Humanoid) باسم:
```
Assets/Characters/MAMO/MAMO_Hero.fbx
```
وسيقوم `BattleArenaSceneBuilder.cs` تلقائيًا بتحميله وربط السلاح والـ Chrono Aura وإخفاء المجسم الهولوغرافي المحايد.
