"""Создаёт файлы .meta с постоянными номерами (GUID) и настройки Unity-проекта.

Запуск: python3 unity_project.py             — создать недостающие .meta, больше ничего не менять
        python3 unity_project.py --check     — только проверить, что всё на месте
        python3 unity_project.py --settings  — заново записать настройки проекта и главную сцену.
                                               Правки, сделанные в окне Project Settings, пропадут

Номера считаются от пути файла, поэтому повторный запуск ничего не ломает. Уже существующие .meta
не трогаются: если файл переименован в Unity, его номер сохраняется."""
import hashlib
import os
import re
import sys

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '../UnityProject'))
ASSETS = os.path.join(ROOT, 'Assets')
SETTINGS = os.path.join(ROOT, 'ProjectSettings')
BRAND = 'Assets/MonsterMart/Branding/'
SCENE = 'Assets/MonsterMart/Scenes/Main.unity'
VERSION, REVISION = '6000.3.30f1', '2fdaaa454674'


def guid(path):
    """Постоянный номер ресурса: берём из .meta, если он уже есть, иначе считаем от пути."""
    meta = os.path.join(ROOT, path + '.meta')
    if os.path.exists(meta):
        found = re.search(r'^guid: ([0-9a-f]{32})', open(meta, encoding='utf-8').read(), re.M)
        if found:
            return found.group(1)
    return hashlib.md5(('MonsterMart:' + path).encode()).hexdigest()


def write(path, text):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with open(path, 'w', encoding='utf-8', newline='\n') as f:
        f.write(text)


def yaml(name, number, kind, body):
    write(os.path.join(SETTINGS, name + '.asset'), '%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n--- !u!' + f'{number} &1\n{kind}:\n' + body.strip('\n') + '\n')


# ------------------------------------------------------------------ настройки проекта

def texture(name):
    return '{fileID: 2800000, guid: %s, type: 3}' % guid(BRAND + name)


def android_icons():
    lines = []
    for kind, sizes, files in ((2, (432, 324, 216, 162, 108, 81), ('icon_background.png', 'icon_foreground.png')),
                               (0, (192, 144, 96, 72, 48, 36), ('icon_square.png',)),
                               (1, (192, 144, 96, 72, 48, 36), ('icon_round.png',))):
        for s in sizes:
            lines.append('    - m_Textures:')
            lines += ['      - ' + texture(f) for f in files]
            lines += [f'      m_Width: {s}', f'      m_Height: {s}', f'      m_Kind: {kind}', '      m_SubKind: ']
    return '\n'.join(lines)


def player():
    yaml('ProjectSettings', 129, 'PlayerSettings', f'''
  m_ObjectHideFlags: 0
  serializedVersion: 28
  productGUID: {hashlib.md5(b'MonsterMart:product').hexdigest()}
  AndroidProfiler: 0
  AndroidFilterTouchesWhenObscured: 0
  AndroidEnableSustainedPerformanceMode: 0
  defaultScreenOrientation: 0
  targetDevice: 2
  useOnDemandResources: 0
  accelerometerFrequency: 0
  companyName: NOVA Games
  productName: Monster Mart
  defaultCursor: {{fileID: 0}}
  cursorHotspot: {{x: 0, y: 0}}
  m_SplashScreenBackgroundColor: {{r: 0.09019608, g: 0.0627451, b: 0.15294118, a: 1}}
  m_ShowUnitySplashScreen: 0
  m_ShowUnitySplashLogo: 0
  m_SplashScreenOverlayOpacity: 1
  m_SplashScreenAnimation: 0
  m_SplashScreenLogoStyle: 1
  m_SplashScreenDrawMode: 0
  m_SplashScreenLogos: []
  defaultScreenWidth: 540
  defaultScreenHeight: 960
  m_ActiveColorSpace: 0
  m_MTRendering: 1
  mipStripping: 0
  m_StackTraceTypes: 010000000100000001000000010000000100000001000000
  iosShowActivityIndicatorOnLoading: -1
  androidShowActivityIndicatorOnLoading: -1
  allowedAutorotateToPortrait: 1
  allowedAutorotateToPortraitUpsideDown: 0
  allowedAutorotateToLandscapeRight: 0
  allowedAutorotateToLandscapeLeft: 0
  useOSAutorotation: 1
  use32BitDisplayBuffer: 1
  preserveFramebufferAlpha: 0
  disableDepthAndStencilBuffers: 0
  androidStartInFullscreen: 1
  androidRenderOutsideSafeArea: 1
  androidUseSwappy: 1
  androidDisplayOptions: 1
  androidBlitType: 0
  androidResizeableActivity: 0
  androidDefaultWindowWidth: 1080
  androidDefaultWindowHeight: 1920
  androidMinimumWindowWidth: 400
  androidMinimumWindowHeight: 300
  androidFullscreenMode: 1
  androidAutoRotationBehavior: 1
  androidPredictiveBackSupport: 0
  androidApplicationEntry: 1
  defaultIsNativeResolution: 0
  macRetinaSupport: 1
  runInBackground: 1
  muteOtherAudioSources: 0
  submitAnalytics: 0
  usePlayerLog: 1
  forceSingleInstance: 1
  useFlipModelSwapchain: 1
  resizableWindow: 1
  gpuSkinning: 0
  meshDeformation: 0
  visibleInBackground: 1
  allowFullscreenSwitch: 1
  fullscreenMode: 3
  loadStoreDebugModeEnabled: 0
  bundleVersion: 0.5.1
  preloadedAssets: []
  enableFrameTimingStats: 0
  allowHDRDisplaySupport: 0
  useHDRDisplay: 0
  hdrBitDepth: 0
  m_ColorGamuts: 00000000
  targetPixelDensity: 30
  resolutionScalingMode: 0
  androidSupportedAspectRatio: 2
  androidMaxAspectRatio: 3
  androidMinAspectRatio: 1
  applicationIdentifier:
    Android: com.novagames.monstermart
    Standalone: com.novagames.monstermart
  buildNumber: {{}}
  overrideDefaultApplicationIdentifier: 1
  AndroidBundleVersionCode: 4
  AndroidMinSdkVersion: 26
  AndroidTargetSdkVersion: 36
  AndroidPreferredInstallLocation: 0
  AndroidPreferredDataLocation: 2
  aotOptions: 
  stripEngineCode: 1
  ForceInternetPermission: 0
  ForceSDCardPermission: 0
  CreateWallpaper: 0
  androidSplitApplicationBinary: 0
  keepLoadedShadersAlive: 0
  StripUnusedMeshComponents: 0
  strictShaderVariantMatching: 0
  VertexChannelCompressionMask: 0
  shaderPrecisionModel: 0
  useCustomMainManifest: 0
  useCustomLauncherManifest: 0
  useCustomMainGradleTemplate: 0
  useCustomLauncherGradleManifest: 0
  useCustomBaseGradleTemplate: 0
  useCustomGradlePropertiesTemplate: 0
  useCustomGradleSettingsTemplate: 0
  useCustomProguardFile: 0
  AndroidTargetArchitectures: 2
  AndroidAllowedArchitectures: -1
  AndroidSplashScreenScale: 2
  androidSplashScreen: {texture('splash.png')}
  AndroidKeystoreName: 
  AndroidKeyaliasName: 
  AndroidEnableArmv9SecurityFeatures: 0
  AndroidEnableArm64MTE: 0
  AndroidBuildApkPerCpuArchitecture: 0
  AndroidTVCompatibility: 0
  AndroidIsGame: 1
  androidAppCategory: 3
  useAndroidAppCategory: 1
  androidAppCategoryOther: 
  AndroidEnableTango: 0
  androidEnableBanner: 0
  androidUseLowAccuracyLocation: 0
  androidUseCustomKeystore: 0
  androidGamepadSupportLevel: 0
  AndroidMinifyRelease: 0
  AndroidMinifyDebug: 0
  AndroidValidateAppBundleSize: 1
  AndroidAppBundleSizeToValidate: 150
  AndroidReportGooglePlayAppDependencies: 1
  androidSymbolsSizeThreshold: 800
  m_BuildTargetIcons:
  - m_BuildTarget: 
    m_Icons:
    - serializedVersion: 2
      m_Icon: {texture('icon_square.png')}
      m_Width: 128
      m_Height: 128
      m_Kind: 0
  m_BuildTargetPlatformIcons:
  - m_BuildTarget: Android
    m_Icons:
{android_icons()}
  m_BuildTargetBatching:
  - m_BuildTarget: Standalone
    m_StaticBatching: 0
    m_DynamicBatching: 0
  - m_BuildTarget: Android
    m_StaticBatching: 0
    m_DynamicBatching: 0
  m_BuildTargetShaderSettings: []
  m_BuildTargetGraphicsJobs:
  - m_BuildTarget: AndroidPlayer
    m_GraphicsJobs: 0
  m_BuildTargetGraphicsAPIs:
  - m_BuildTarget: AndroidPlayer
    m_APIs: 150000000b000000
    m_Automatic: 1
  m_BuildTargetVRSettings: []
  m_DefaultShaderChunkSizeInMB: 16
  m_DefaultShaderChunkCount: 0
  openGLRequireES31: 0
  openGLRequireES31AEP: 0
  openGLRequireES32: 0
  m_TemplateCustomTags: {{}}
  mobileMTRendering:
    Android: 1
  m_BuildTargetDefaultTextureCompressionFormat:
  - serializedVersion: 3
    m_BuildTarget: Android
    m_Formats: 03000000
  playModeTestRunnerEnabled: 0
  runPlayModeTestAsEditModeTest: 0
  actionOnDotNetUnhandledException: 1
  enableInternalProfiler: 0
  logObjCUncaughtExceptions: 1
  enableCrashReportAPI: 0
  scriptingDefineSymbols: {{}}
  additionalCompilerArguments: {{}}
  platformArchitecture: {{}}
  scriptingBackend:
    Android: 1
  il2cppCompilerConfiguration:
    Android: 1
  il2cppCodeGeneration: {{}}
  il2cppStacktraceInformation: {{}}
  managedStrippingLevel:
    Android: 1
  incrementalIl2cppBuild: {{}}
  suppressCommonWarnings: 1
  allowUnsafeCode: 0
  useDeterministicCompilation: 1
  additionalIl2CppArgs: 
  scriptingRuntimeVersion: 1
  gcIncremental: 1
  gcWBarrierValidation: 0
  apiCompatibilityLevelPerPlatform: {{}}
  editorAssembliesCompatibilityLevel: 1
  m_RenderingPath: 1
  m_MobileRenderingPath: 1
  cloudServicesEnabled: {{}}
  apiCompatibilityLevel: 6
  captureStartupLogs: {{}}
  activeInputHandler: 0
  windowsGamepadBackendHint: 0
  cloudProjectId: 
  framebufferDepthMemorylessMode: 0
  qualitySettingsNames: []
  projectName: 
  organizationId: 
  cloudEnabled: 0
  legacyClampBlendShapeWeights: 0
  platformRequiresReadableAssets: 0
  virtualTexturingSupportEnabled: 0
  insecureHttpOption: 0
''')


def quality():
    # Один уровень: LOW / MEDIUM / HIGH переключает сама игра (PerformanceManager).
    yaml('QualitySettings', 47, 'QualitySettings', '''
  m_ObjectHideFlags: 0
  serializedVersion: 5
  m_CurrentQuality: 0
  m_QualitySettings:
  - serializedVersion: 2
    name: Monster Mart
    pixelLightCount: 0
    shadows: 0
    shadowResolution: 0
    shadowProjection: 1
    shadowCascades: 1
    shadowDistance: 20
    shadowNearPlaneOffset: 3
    shadowCascade2Split: 0.33333334
    shadowCascade4Split: {x: 0.06666667, y: 0.2, z: 0.46666667}
    shadowmaskMode: 0
    skinWeights: 1
    textureQuality: 0
    anisotropicTextures: 0
    antiAliasing: 4
    softParticles: 0
    softVegetation: 0
    realtimeReflectionProbes: 0
    billboardsFaceCameraPosition: 0
    vSyncCount: 0
    lodBias: 1
    maximumLODLevel: 0
    streamingMipmapsActive: 0
    streamingMipmapsAddAllCameras: 1
    streamingMipmapsMemoryBudget: 512
    streamingMipmapsRenderersPerFrame: 512
    streamingMipmapsMaxLevelReduction: 2
    streamingMipmapsMaxFileIORequests: 1024
    particleRaycastBudget: 4
    asyncUploadTimeSlice: 2
    asyncUploadBufferSize: 16
    asyncUploadPersistentBuffer: 1
    resolutionScalingFixedDPIFactor: 1
    customRenderPipeline: {fileID: 0}
    excludedTargetPlatforms: []
  m_PerPlatformDefaultQuality:
    Android: 0
    Standalone: 0
''')


def graphics():
    builtin = '{fileID: %d, guid: 0000000000000000f000000000000000, type: 0}'
    yaml('GraphicsSettings', 30, 'GraphicsSettings', '''
  m_ObjectHideFlags: 0
  serializedVersion: 16
  m_Deferred:
    m_Mode: 0
    m_Shader: {fileID: 0}
  m_DeferredReflections:
    m_Mode: 0
    m_Shader: {fileID: 0}
  m_ScreenSpaceShadows:
    m_Mode: 0
    m_Shader: {fileID: 0}
  m_DepthNormals:
    m_Mode: 0
    m_Shader: {fileID: 0}
  m_MotionVectors:
    m_Mode: 0
    m_Shader: {fileID: 0}
  m_LightHalo:
    m_Mode: 0
    m_Shader: {fileID: 0}
  m_LensFlare:
    m_Mode: 0
    m_Shader: {fileID: 0}
  m_VideoShadersIncludeMode: 0
  m_AlwaysIncludedShaders:
''' + '\n'.join('  - ' + builtin % n for n in (7, 15104, 15105, 15106, 10753, 10770, 10783)) + '''
  m_PreloadedShaders: []
  m_PreloadShadersBatchTimeLimit: -1
  m_SpritesDefaultMaterial: ''' + builtin % 10754 + '''
  m_CustomRenderPipeline: {fileID: 0}
  m_TransparencySortMode: 0
  m_TransparencySortAxis: {x: 0, y: 0, z: 1}
  m_DefaultRenderingPath: 1
  m_DefaultMobileRenderingPath: 1
  m_TierSettings: []
  m_LightmapStripping: 0
  m_FogStripping: 0
  m_InstancingStripping: 0
  m_BrgStripping: 0
  m_AlbedoSwatchInfos: []
  m_RenderPipelineGlobalSettingsMap: {}
  m_ShaderBuildSettings:
    keywordDeclarationOverrides: []
  m_LightsUseLinearIntensity: 0
  m_LightsUseColorTemperature: 0
  m_LogWhenShaderIsCompiled: 0
''')


def axis(name, negative='', positive='', alt_negative='', alt_positive='', gravity=1000, dead=.001, sensitivity=1000, snap=0, invert=0, kind=0, number=0):
    return f'''
  - serializedVersion: 3
    m_Name: {name}
    descriptiveName: 
    descriptiveNegativeName: 
    negativeButton: {negative}
    positiveButton: {positive}
    altNegativeButton: {alt_negative}
    altPositiveButton: {alt_positive}
    gravity: {gravity}
    dead: {dead}
    sensitivity: {sensitivity}
    snap: {snap}
    invert: {invert}
    type: {kind}
    axis: {number}
    joyNum: 0'''


def others():
    # Оси нужны стандартному модулю ввода интерфейса (StandaloneInputModule).
    yaml('InputManager', 13, 'InputManager', '''
  m_ObjectHideFlags: 0
  serializedVersion: 2
  m_Axes:''' + axis('Horizontal', 'left', 'right', 'a', 'd', 3, .001, 3, 1)
         + axis('Vertical', 'down', 'up', 's', 'w', 3, .001, 3, 1)
         + axis('Mouse X', gravity=0, dead=0, sensitivity=.1, kind=1, number=0)
         + axis('Mouse Y', gravity=0, dead=0, sensitivity=.1, kind=1, number=1)
         + axis('Mouse ScrollWheel', gravity=0, dead=0, sensitivity=.1, kind=1, number=2)
         + axis('Horizontal', gravity=0, dead=.19, sensitivity=1, kind=2, number=0)
         + axis('Vertical', gravity=0, dead=.19, sensitivity=1, invert=1, kind=2, number=1)
         + axis('Submit', positive='return', alt_positive='joystick button 0')
         + axis('Submit', positive='enter', alt_positive='space')
         + axis('Cancel', positive='escape', alt_positive='joystick button 1') + '\n  m_UsePhysicalKeys: 1\n')
    yaml('AudioManager', 11, 'AudioManager', '''
  m_ObjectHideFlags: 0
  serializedVersion: 2
  m_Volume: 1
  Rolloff Scale: 1
  Doppler Factor: 0
  Default Speaker Mode: 2
  m_SampleRate: 0
  m_DSPBufferSize: 512
  m_VirtualVoiceCount: 64
  m_RealVoiceCount: 32
  m_SpatializerPlugin: 
  m_AmbisonicDecoderPlugin: 
  m_DisableAudio: 0
  m_VirtualizeEffects: 1
  m_RequestedDSPBufferSize: 512
''')
    yaml('TimeManager', 5, 'TimeManager', '''
  m_ObjectHideFlags: 0
  Fixed Timestep: 0.02
  Maximum Allowed Timestep: 0.1
  m_TimeScale: 1
  Maximum Particle Timestep: 0.03
''')
    yaml('TagManager', 78, 'TagManager', '''
  serializedVersion: 3
  tags: []
  layers:
  - Default
  - TransparentFX
  - Ignore Raycast
  - 
  - Water
  - UI
''' + '  - \n' * 26 + '''  m_SortingLayers:
  - name: Default
    uniqueID: 0
    locked: 0
  m_RenderingLayers:
  - Default
''')
    yaml('EditorBuildSettings', 1045, 'EditorBuildSettings', f'''
  m_ObjectHideFlags: 0
  serializedVersion: 2
  m_Scenes:
  - enabled: 1
    path: {SCENE}
    guid: {guid(SCENE)}
  m_configObjects: {{}}
  m_UseUCBPForAssetBundles: 0
''')
    yaml('EditorSettings', 159, 'EditorSettings', '''
  m_ObjectHideFlags: 0
  serializedVersion: 11
  m_SerializationMode: 2
  m_LineEndingsForNewScripts: 0
  m_DefaultBehaviorMode: 0
  m_SpritePackerMode: 0
  m_ProjectGenerationIncludedExtensions: txt;xml;fnt;cd;asmdef;asmref;rsp
  m_ProjectGenerationRootNamespace: 
  m_AsyncShaderCompilation: 1
  m_PrefabModeAllowAutoSave: 1
  m_EnterPlayModeOptionsEnabled: 1
  m_EnterPlayModeOptions: 0
  m_SerializeInlineMappingsOnOneLine: 1
  m_AssetPipelineMode: 1
  m_CacheServerMode: 0
''')
    # Облачные службы Unity (аналитика, реклама, покупки, отчёты о сбоях) выключены.
    yaml('UnityConnectSettings', 310, 'UnityConnectSettings', '''
  m_ObjectHideFlags: 0
  serializedVersion: 1
  m_Enabled: 0
  m_TestMode: 0
  CrashReportingSettings:
    m_Enabled: 0
    m_CaptureEditorExceptions: 0
  UnityPurchasingSettings:
    m_Enabled: 0
    m_TestMode: 0
  UnityAnalyticsSettings:
    m_Enabled: 0
    m_TestMode: 0
    m_InitializeOnStartup: 0
  UnityAdsSettings:
    m_Enabled: 0
    m_InitializeOnStartup: 0
    m_TestMode: 0
    m_IosGameId: 
    m_AndroidGameId: 
    m_GameIds: {}
    m_GameId: 
  PerformanceReportingSettings:
    m_Enabled: 0
''')
    yaml('VersionControlSettings', 890905787, 'VersionControlSettings', '''
  m_ObjectHideFlags: 0
  m_Mode: Visible Meta Files
''')
    write(os.path.join(SETTINGS, 'ProjectVersion.txt'), f'm_EditorVersion: {VERSION}\nm_EditorVersionWithRevision: {VERSION} ({REVISION})\n')
    write(os.path.join(ROOT, 'Packages/manifest.json'), '''{
  "dependencies": {
    "com.unity.ide.rider": "3.1.0",
    "com.unity.ide.visualstudio": "2.0.26",
    "com.unity.test-framework": "1.6.0",
    "com.unity.ugui": "2.0.0",
    "com.unity.modules.androidjni": "1.0.0",
    "com.unity.modules.audio": "1.0.0",
    "com.unity.modules.imageconversion": "1.0.0",
    "com.unity.modules.imgui": "1.0.0",
    "com.unity.modules.jsonserialize": "1.0.0",
    "com.unity.modules.ui": "1.0.0",
    "com.unity.modules.unitywebrequest": "1.0.0"
  }
}
''')


def scene():
    """Главная сцена почти пустая: магазин собирает код (Bootstrap → GameManager)."""
    write(os.path.join(ROOT, SCENE), '''%YAML 1.1
%TAG !u! tag:unity3d.com,2011:
--- !u!29 &1
OcclusionCullingSettings:
  m_ObjectHideFlags: 0
  serializedVersion: 2
  m_OcclusionBakeSettings:
    smallestOccluder: 5
    smallestHole: 0.25
    backfaceThreshold: 100
  m_SceneGUID: 00000000000000000000000000000000
  m_OcclusionCullingData: {fileID: 0}
--- !u!104 &2
RenderSettings:
  m_ObjectHideFlags: 0
  serializedVersion: 10
  m_Fog: 0
  m_AmbientSkyColor: {r: 0.21, g: 0.17, b: 0.33, a: 1}
  m_AmbientIntensity: 1
  m_AmbientMode: 3
  m_SkyboxMaterial: {fileID: 0}
  m_HaloStrength: 0
  m_FlareStrength: 0
  m_DefaultReflectionMode: 1
  m_DefaultReflectionResolution: 16
  m_ReflectionBounces: 1
  m_ReflectionIntensity: 0
  m_CustomReflection: {fileID: 0}
  m_Sun: {fileID: 0}
--- !u!157 &3
LightmapSettings:
  m_ObjectHideFlags: 0
  serializedVersion: 13
  m_BakeOnSceneLoad: 0
  m_GISettings:
    serializedVersion: 2
    m_BounceScale: 1
    m_IndirectOutputScale: 1
    m_AlbedoBoost: 1
    m_EnvironmentLightingMode: 0
    m_EnableBakedLightmaps: 0
    m_EnableRealtimeLightmaps: 0
  m_LightingDataAsset: {fileID: 0}
  m_LightingSettings: {fileID: 0}
--- !u!196 &4
NavMeshSettings:
  serializedVersion: 2
  m_ObjectHideFlags: 0
  m_NavMeshData: {fileID: 0}
--- !u!1 &1000001
GameObject:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {fileID: 0}
  m_PrefabInstance: {fileID: 0}
  m_PrefabAsset: {fileID: 0}
  serializedVersion: 6
  m_Component:
  - component: {fileID: 1000002}
  m_Layer: 0
  m_Name: "\\u041D\\u0430\\u0436\\u043C\\u0438\\u0442\\u0435 Play: \\u043C\\u0430\\u0433\\u0430\\u0437\\u0438\\u043D \\u0441\\u043E\\u0431\\u0435\\u0440\\u0451\\u0442\\u0441\\u044F \\u0441\\u0430\\u043C"
  m_TagString: EditorOnly
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &1000002
Transform:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {fileID: 0}
  m_PrefabInstance: {fileID: 0}
  m_PrefabAsset: {fileID: 0}
  m_GameObject: {fileID: 1000001}
  serializedVersion: 2
  m_LocalRotation: {x: 0, y: 0, z: 0, w: 1}
  m_LocalPosition: {x: 0, y: 0, z: 0}
  m_LocalScale: {x: 1, y: 1, z: 1}
  m_ConstrainProportionsScale: 0
  m_Children: []
  m_Father: {fileID: 0}
  m_LocalEulerAnglesHint: {x: 0, y: 0, z: 0}
--- !u!1660057539 &9223372036854775807
SceneRoots:
  m_ObjectHideFlags: 0
  m_Roots:
  - {fileID: 1000002}
''')


# ------------------------------------------------------------------ файлы .meta

def wanted():
    for base, folders, files in os.walk(ASSETS):
        folders[:] = sorted(d for d in folders if not d.startswith('.') and not d.endswith('~'))
        for d in folders:
            yield os.path.relpath(os.path.join(base, d), ROOT), True
        for f in sorted(files):
            if not f.endswith('.meta') and not f.startswith('.') and not f.endswith('~'):
                yield os.path.relpath(os.path.join(base, f), ROOT), False


def metas(check):
    seen, missing, made = {}, [], 0
    for path, folder in wanted():
        meta = os.path.join(ROOT, path + '.meta')
        if not os.path.exists(meta):
            missing.append(path)
            if not check:
                write(meta, f'fileFormatVersion: 2\nguid: {guid(path)}\n' + ('folderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n' if folder else ''))
                made += 1
        g = guid(path)
        if g in seen:
            raise SystemExit(f'Одинаковый номер у {path} и {seen[g]}')
        seen[g] = path
    orphan = [os.path.relpath(os.path.join(b, f), ROOT) for b, _, fs in os.walk(ASSETS) for f in fs if f.endswith('.meta') and not os.path.exists(os.path.join(b, f[:-5]))]
    return len(seen), missing, made, orphan


def main():
    check, settings = '--check' in sys.argv, '--settings' in sys.argv
    if settings:
        scene()
    total, missing, made, orphan = metas(check)
    if settings:
        player(); quality(); graphics(); others()
    print(f'Ресурсов: {total}, создано .meta: {made}' + (f', без .meta: {len(missing)}' if check else ''))
    for p in orphan:
        print('Лишний .meta без файла:', p)
    if (check and missing) or orphan:
        sys.exit(1)


if __name__ == '__main__':
    main()
