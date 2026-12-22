# 核子工艺 · Baiye Fusion Power 0.5.1 测试版

0.5.1 · 统一精制、增殖、聚变及三α核合成设备的库存、发电、热量和储电显示。微量燃料与质量亏损可显示为克或毫克。 本版仅调整显示。

《缺氧：眼冒金星！》四机核燃料循环。完成高级核能研究后，在精炼、辐射和电力菜单查找，也可以搜索“核子工艺”。本版只有四座重制建筑。

## 升级前必读

**先在旧版另存副本。新版直接使用新接口，旧管线不会自动改接。** 保留建筑内部 ID 和原有库存组件顺序，以便旧存档有机会加载，但尚未在游戏内验证。原来的两台同位素分离器会各自对应新版盐水精制器，不自动合并、拆除或退款。建议先关停并排空旧厂、清理旧管线，再用存档副本测试。不要覆盖旧存档。

希望继续使用原生产线时，下载 [旧版 v0.4.9](https://github.com/baiye-gift/BaiyeFusionPower/releases/tag/v0.4.9)，并使用升级前的存档。退出游戏后将 ZIP 内的 BaiyeFusionPower 文件夹放入文档目录下的 Klei/OxygenNotIncluded/mods/local。工坊版和本地版只启用一个。禁止把不同版本的 DLL、动画或构建文件混在一起。

## 布局与接管

建议上层从左到右放聚变堆和三α炉，下层左起放精制器与增殖器，中间隔一格楼板。主体宽 9 格、高 8 格，冷却、储气和轨道设备另计。各建筑从左往右数列，自下而上数层。

1. 盐水精制器左下接普通盐水或浓盐水，右下排淡水，右中出氘。不要将回水送回原料入口。满速每秒 1 kg 原料产 20 g 氘和 60 g 锂-6。普通盐水同时产水 910 g 和盐 10 g，浓盐水产水 680 g 和盐 240 g。锂与盐分别约 1 kg 和 5 kg 一批落地，可在侧栏排出余量。
2. 氘管同时通向增殖器左中和反应堆底排第 3 格。复制人或清扫器向增殖器送锂。增殖器左上出氚接堆底第 4 格，中上出氦，右下排普通氢。氢要单独回收。启动每秒消耗 20 g 氘，产生 15 g 氚和 5 g 氢。
3. 堆顶第 2 格进过冷液，第 3 格出热液。提供外部电力、至少 2 kg 氚、20 kg 过冷液及氘。满速每秒用 20 g 氘、30 g 氚，堆底第 5 格出氦 40 g。向 8 格内一台增殖器提供 10 g/s 中子当量。增殖器使用 60 g/s 锂再生 30 g/s 氚和 40 g/s 氦，短暂停机时等待中子。
4. 两路氦汇流到三α炉左下，另接储气支路。三α炉可选，额定每秒消耗 80 g 氦产约 79.95 g 精炼碳。顶排第 2 格进过冷液、第 3 格排热液。右下接运输轨道，或切换落地模式。默认 5 kg 一批，满速约 63 秒。两台炉各需独立循环 10 kg/s 过冷液，散热预算约 2 和 0.55 MDTU/s。

## 运行控制

配置侧栏支持原料筛选、增殖器模式和绑定、反应堆负荷、精炼碳批量和落地方式。右上角自动化输出可选择故障、生产中、低储备、积压、冷却异常或合成炉已出货。输入气体不匹配时检查管道内容并清管。建筑主菜单的模组选项用于设置新建筑默认值。PLib 随包附带，许可见 PLib-LICENSE.txt。

## 验证边界

本版是离线测试包。需在游戏里核对多气口、不同负荷、氦气汇流、轨道实际收货、配置侧栏、蓝图、旧档重接和保存再读取。当前采用 80 g/s 标准合成，未启用提速和可变冷却。按正常产率长期运行时，下游停机造成的氦积压需要另行储存或消纳。

## 构建和安装

### 筛选器与电线（0.4.1）

原版气液筛选器的列表通过 `GameTagExtensions.Create()` 构造选材，而实际分流通过 `CreateTag()` 比较管道包。0.4.1 同时修正两个入口，对本模组 11 种元素相态都返回加载后的真实元素标签；已选择的标准氦气选项可以继续使用，无需重建筛选器。筛选器仍遵循原版供电、连接和出口堵塞规则。

本模组使用现有高负荷线路，不新增电线。原版高负荷电线为 20 kW、高负荷导线为 50 kW；第三方电力模组可能改写容量，以游戏面板为准。选用面板至少显示 50 kW 的线与对应桥/接合板，连接两座炉、电池及核子设备；细线支路通过变压器隔离，避免让低容量线或桥直接混入主网。

反应堆加三α炉额定发电能力为 20.4 kW；发电上限和实际电路负载分别计算，原版以实际负载与线/桥的承载判定过载。一台精制器、增殖器、反应堆、三α炉合计自身需求为 5.36 kW，冷却液冷机、泵和筛选器另计。本模组不改动第三方电力模组设置。

从源码构建需要 .NET 8 SDK 和已安装的《缺氧》。在项目根目录用 PowerShell 执行，按自己的 Steam 库调整 `GameManaged`：

```powershell
$gameManaged = 'D:\Steam\steamapps\common\OxygenNotIncluded\OxygenNotIncluded_Data\Managed'
$modDirectory = Join-Path ([Environment]::GetFolderPath('MyDocuments')) 'Klei/OxygenNotIncluded/mods/local/BaiyeFusionPower'
./FusionPower/tools/build-package.ps1 -GameManaged $gameManaged -InstallTo $modDirectory
```

游戏运行期间不要覆盖安装目录；只打包时省略 `-InstallTo`。打包结果在 `FusionPower/dist/BaiyeFusionPower/`。仓库已包含 KAnim 及完整 SCML 源图；若修改了建筑图，可先运行 `FusionPower/tools/build-anims-v2.ps1 -Kanimal <kanimal-cli.exe 路径>` 重新生成。源码构建不下载或分发游戏 DLL。

## 美术与构建

重新生成动画需要 PowerShell、Node.js、@resvg/resvg-js 2.6.2、Python Pillow 和 kanimal-cli。已有导出资产时只需 .NET SDK 及本地游戏 Managed 目录。游戏 DLL 不随包分发。

```powershell
npm install --no-save --no-package-lock --prefix FusionPower/dist/art @resvg/resvg-js@2.6.2
$env:NODE_PATH=(Resolve-Path FusionPower/dist/art/node_modules).Path
./FusionPower/tools/build-anims-v2.ps1 -Kanimal kanimal-cli.exe
python FusionPower/tools/verify-anims.py --preview FusionPower/dist/verification-0.5.0
./FusionPower/tools/build-package.ps1
dotnet run --project FusionPower/tests/Regression -c Release
```

## 许可

白楪（baiye-gift）的原创内容采用 [MIT + NO CLAUDE License（MITNC-1.0）](LICENSE) 源码可用许可。再分发和衍生作品须保留第 2 条对 Anthropic 等主体的授权限制。游戏资源及第三方内容沿用各自的许可条款。

随附的 PLib 由 Peter Han 编写，沿用其 [MIT 许可](FusionPower/lib/PLib-LICENSE.txt)。
