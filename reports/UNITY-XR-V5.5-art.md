# 潮汐邮局美术清单与角色设定

UNITY-XR-V5.5 · Pasukalu · 2026-12-15

## 美术目标

车站的站名牌、纸票、老式机械柜与信件共用同一套视觉语言。主底墨绿 #123B36，纸白 #FFF4DF，暮金 #B87E1E，朱橙 #BF481F。回声青用于指尖、腕点、落点和可用状态。金环指示下一步，朱橙表达按下，保留文字和形状变化以辅助辨色。避免装饰覆盖人脸、纸船、信件和归档灯。

| 角色 | 跨场景识别特征 | 画面安排 |
|---|---|---|
| 三日月澪 | 银灰色发髻、金色月牙、圆眼镜、深蓝车站制服和领带，年长成年女性 | 双人像左边，制服肩线与帽檐清楚，保留笑纹和暮光轮廓 |
| アオイ | 靛青短发、青绿发尾、成对金发夹、黄色外套和录音机，成年女性 | 双人像右边，发夹和外套与暮蓝天空分离 |
| 重逢 | 朱橙纸船连接两人，暮金逆光，海面与站台共同入画 | 归档前后使用不同瞬间，信件仍由原有三语资产承载 |

## 实际接入

| 路径或入口 | 格式与导入 | 用途 |
|---|---|---|
| pico-unity/Assets/Resources/Brand/Reunion55.png | 1774 × 887，2:1 PNG，sRGB，Clamp，NPOT 不缩放，三线性，11 层 mip，Aniso 4，Android ASTC 5×5，上限 2048 | 新增一幅图像生成辅助的原创双人合照。参考项目既有 shared-assets/Tide/duet.png，首次归档后出现在图鉴第 5 页。属于平面插画。 |
| pico-unity/Assets/Tide/Media/letter0.png 至 letter2.png | 既有三张 1536 × 3168 PNG，每张 11 个 1536 × 288 条带。Clamp，三线性，12 层 mip，Aniso 4，Android ASTC 5×5，上限 4096 | 保留三语 33 页，调整导入与条带采样边界。 |
| RailBoard.PracticeTicket、HandVisuals、StationPractice | 运行时世界空间 Canvas，380 × 192 设计单位，程序化色块、动态字体、环与线段 | 练习票、双时代站名、印章变色、虚拟手、腕环、掌心位置预览，训练物件与存档道具隔离。 |
| StationSurface、StationField、V4Water、StationCutoutFast、Tide.shader | 既有着色器增量修改与纹理采样调整 | 斜向地面纹理、金属与混凝土细节、室内外光场过渡、叶片顶点光、浅岸波幅与反射、轨床折射深度。继续使用现有光场、材质及双眼宏。 |
| Resources/TideGrove.asset、GroveCanopy、叶片图集导入元数据 | 136 区块，近远两套网格，复用原 UV。alpha 阈值 0.34，mip 保持覆盖率 | 隔离档 A/B 实验，未默认启用分区 LOD。 |

Editor 导入日志为 RGBA32，设备实际解码、内存与双眼观感待验。新增图像未用于无缝贴图或三维角色。既有角色单人插画、机械柜、票、信纸、邮戳、纸船与宣传图继续沿用。未新建整套人物立绘、宣传海报、全套木材/玻璃纹理或重烘整个站台光照。识别不清的材质仍需在头显内按距离复核。

验收包中 `builds/V55/Editor/album.png` 为合照入册，`reunion-1.png` 与 `reunion-2.png` 为重逢，`practice-ticket.png`、`wrist-key.png`、`palm-actions.png` 与 `practice-preview.png` 为新增手势界面。全部为 Editor 单目画面。
