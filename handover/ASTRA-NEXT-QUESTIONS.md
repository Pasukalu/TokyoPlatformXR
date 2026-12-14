# ASTRA-NEXT-QUESTIONS — FAST-01 之后

日期：2026-12-14

## 已解决，不需重做

- **VRChat 世界构建 Failure 根因已定位并修复**：`RunExportSceneResource` 是异步流程；此前 `Astra02Build.Run` 返回后 `-quit` 提前终止。现通过反射注册 SDK 内部 `RegisterBuildSuccessCallback` / `RegisterBuildErrorCallback` 并等待真实完成，候选世界成功产出 `builds/FAST-01/TokyoPlatform-Astra02-final.vrcw`（97,698,626 B，UnityFS）。
- **PICO 局部常量地面已实际显示**：只改 mesh 44 地面材质，地面 ROI 平均亮度 10.81→30.56，近黑 69.5%→0%。完整可运行 APK 已保存。**不再重复 CPU 光片或 UV1 元数据研究。**

## 需要 Astra 下一轮（高级推理/验证）

1. **PICO Unity XR/OpenXR 路线可行性**：Astra Max 将集中验证；需要给出最小工程、Spatial SDK 6.3.4 资产（GLB/PNG 纹理/场景）迁移清单、PICO Unity/OpenXR 对 `TEXCOORD_1` 光照贴图、静态合批、移动/交互的支持证据。
2. **PICO UV1 为何在 Kotlin 直载无效**：已有 map 覆盖层与六机位证据（`logs/FAST-01/pico-*-map.png`）；需要判断是 PICO loader 丢弃 UV1、emissive 路径不支持，还是覆盖层节点/材质被跳过。结论只影响未来 Unity 路线，不再阻塞当前 VRChat。
3. **VRChat 真正 HDR 天空与曝光**：当前 2026 是改进的程序化黄昏（`TokyoSky2026.mat`），不是 HDR 环境图；需要 HDR 生成/导入、线性曝光、太阳高光与色调映射校准，不能只调 tint。
4. **VRChat 水体与反射**：当前只加了透明浅水试片 `FAST01_Puddle.mat`，没有真实平面反射/折射/深度吸收；需要确定 Built-in 下的低成本平面反射或预滤 cubemap 方案，并验证 PC/PCVR 双眼。
5. **植被透光、风摆与玻璃/金属**：`StationCutout` 已有 `_LeafTransmission` 接口，本轮未逐项调；需要真实叶片法线/背光/风动/玻璃排序测试，不能用一个参数全局套。
6. **候选世界接入正式 VRChat 场景**：候选 `.vrcw` 构建成功，但正式主场景未替换；需要客户端/PCVR 六机位、菜单、座椅、拾取、售货机、Udon/多人回归后才允许替换。
7. **PICO 回归与正式包策略**：PICO 已暂停，正式生产 APK 未替换；需要决定是否保留 Kotlin 作为稳定版、后续是否只做维护，以及 `builds/FAST-01/TokyoPlatform-PICO-constant.apk` 是否作为过渡体验包。

## 证据入口

- `reports/FAST-01-report.md`
- `builds/FAST-01/TokyoPlatform-Astra02-final.vrcw`（SHA256 `85A05F87…`）
- `builds/FAST-01/TokyoPlatform-PICO-constant.apk`（SHA256 `F094309A…`）
- `builds/FAST-01/vrc-shots/`、`builds/FAST-01/pico-shots/`
- `logs/FAST-01/vrc-build.log`、`artifacts.json`、`pico-preserved.json`
- `builds/FAST-01/vrc-source/Astra02Build.cs`（构建修复）
