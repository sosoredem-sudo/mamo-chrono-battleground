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

## طريقة استخراج APK حقيقي عبر GitHub Cloud Build (بدون كمبيوتر شخصي)

1. افتح تبويب **Actions** → اختر **Request Unity Activation File (.alf)** → اضغط **Run workflow** ثم نزّل ملف `Unity_v2022.3.42f1.alf`.
2. افتح `https://license.unity3d.com/manual` من هاتفك وارفع ملف `.alf` واختر **Unity Personal** لتنزيل ملف الترخيص `.ulf`.
3. افتح المستودع على GitHub → **Settings** → **Secrets and variables** → **Actions**.
4. أضف أسرار ترخيص Unity (اختر طريقة واحدة):
   - **Unity Personal (مجاني):** أضف `UNITY_LICENSE` (محتوى ملف `.ulf` كاملًا).
   - **Unity Plus/Pro:** أضف `UNITY_EMAIL` و`UNITY_PASSWORD` و`UNITY_SERIAL`.
5. ادخل إلى تبويب **Actions** → اختر **Build MAMO Android 14 ARM64 APK (GameCI)** → اضغط **Run workflow**.
6. عند اكتمال البناء، نزّل ملف `MAMO_ChronoBattleground_Android14_ARM64_APK` وثبّت ملف `.apk` مباشرة على هاتف Android 14.

---

## إضافة نموذج شخصية MAMO الأصلي

ضع نموذج `.fbx` البشري (Humanoid) باسم:
```
Assets/Characters/MAMO/MAMO_Hero.fbx
```
وسيقوم `BattleArenaSceneBuilder.cs` تلقائيًا بتحميله وربط السلاح والـ Chrono Aura وإخفاء المجسم الهولوغرافي المحايد.
