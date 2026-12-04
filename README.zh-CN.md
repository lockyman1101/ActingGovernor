# 代理总督

[English](README.md)

适用于《骑马与砍杀 2：霸主》1.5.7.125802 单机。玩家家族的空缺城镇或城堡会获得一名无家族流浪者代理总督，管理技能 75–100，每日领取 25 第纳尔。代理使用原版总督职位，不占家族成员或同伴名额。

从原版总督界面撤任后，旧人退场，下个游戏小时可补一名新人。围城中或正式总督在途时暂停补位。失地即停薪清退，重新获封后可再次补位。

## 安装与回滚

1. 保留启用模组前的独立存档，退出游戏。
2. 把发布 ZIP 解压到游戏目录，确认存在 `Modules/ActingGovernor/SubModule.xml`。在启动器中先启用 Bannerlord.Harmony（测试的库版本为 2.4.2），再启用 Acting Governor。Improved Garrisons 为可选模组。
3. 回滚时禁用本模组、移走同名模块目录，再读取启用前的存档。由 0.2 升级时使用存档副本；用过首版的战役请使用首次启用前的备份或新战役。首版记录不足以识别所有生成的英雄。

## 构建与验证

在仓库根目录使用 .NET 8 SDK 运行：

```sh
dotnet build ActingGovernor -c Release
dotnet run --project Tests
```

DLL 位于 `ActingGovernor/bin/Release/net472/`。参考程序集与 Harmony 通过 NuGet 获取。安装包只含本模块 DLL、模块清单与使用说明。

玩家已反馈 0.3 在游戏中运行正常。自动化测试使用模拟战役与真实 Harmony 库，覆盖连续 25 次撤换、按小时补位、工资去重、失地重获、正式总督在途及存档状态恢复。尚未独立完成 War Sails 与 Improved Garrisons 同开时的全面验证。
