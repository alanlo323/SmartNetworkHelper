# SmartNetworkHelper

Windows 雙網路管理工具，讓你同時透過有線（公司內網）和無線（外部網際網路）連線，自動設定 Windows 路由表讓流量正確分流。

## 功能

- **雙網路同時管理**：選擇有線和無線介面卡，一鍵套用路由分流規則
- **自動路由設定**：外網流量走 Wi-Fi，私有網段（公司內網）走有線
- **即時狀態監控**：顯示連線狀態、IP 位址、閘道、速度、DNS
- **自訂路由規則**：新增任意路由規則，支援內網/外網/自訂類型
- **設定自動保存**：記住上次選擇的介面卡、路由規則和視窗位置

## 截圖

```
┌──────────────────────────────────────────────────────────┐
│  [重新整理]  [套用路由]  [清除路由]                        │
├──────────────────────────────────────────────────────────┤
│  有線(內網): [Ethernet ▼]  ● 192.168.1.5                 │
│  無線(外網): [Wi-Fi    ▼]  ● 10.20.30.40                 │
├──────────────────────────────────────────────────────────┤
│  ┌─ 有線網路 ─────────────┐  ┌─ 無線網路 ───────────────┐ │
│  │ ● 已連線               │  │ ● 已連線                  │ │
│  │ IP:  192.168.1.5       │  │ IP:  10.20.30.40          │ │
│  └────────────────────────┘  └───────────────────────────┘ │
├──────────────────────────────────────────────────────────┤
│  路由規則: [啟用] 目標網路  子網路遮罩  閘道  類型  Metric │
├──────────────────────────────────────────────────────────┤
│  操作記錄                                                 │
├──────────────────────────────────────────────────────────┤
│  ● 監控中  |  路由規則已成功套用  |  管理員模式: ✓         │
└──────────────────────────────────────────────────────────┘
```

## 需求

- Windows 10 / 11
- [.NET 10 Runtime](https://dotnet.microsoft.com/download/dotnet/10.0)
- **管理員權限**（修改路由表需要）

## 安裝與執行

### 直接執行

1. 下載 Release 中的 `SmartNetworkHelper.exe`
2. 以**系統管理員身份**執行（程式會自動提示 UAC）

### 從原始碼建置

```bash
git clone https://github.com/your-username/SmartNetworkHelper
cd SmartNetworkHelper
dotnet build src/SmartNetworkHelper/SmartNetworkHelper.csproj -c Release
```

## 使用方式

1. 以管理員身份啟動程式
2. 在「有線網路」下拉選單選擇公司有線介面卡
3. 在「無線網路」下拉選單選擇 Wi-Fi 介面卡
4. 點擊「**套用路由**」

程式會自動設定以下路由：

| 目標網路 | 遮罩 | 走向 | 說明 |
|---------|------|------|------|
| `0.0.0.0` | `0.0.0.0` | Wi-Fi | 預設路由（外網） |
| `10.0.0.0` | `255.0.0.0` | 有線 | A 類私有網段 |
| `172.16.0.0` | `255.240.0.0` | 有線 | B 類私有網段 |
| `192.168.0.0` | `255.255.0.0` | 有線 | C 類私有網段 |

### 自訂路由規則

在「路由規則管理」區域點擊「**+ 新增規則**」，填入目標網路和子網路遮罩，選擇類型（內網/外網），儲存後套用即生效。

### 設定檔

設定自動保存至：`%APPDATA%\SmartNetworkHelper\settings.json`

## 技術架構

| 層級 | 技術 |
|------|------|
| UI | WPF (.NET 10) |
| 架構 | MVVM (CommunityToolkit.Mvvm) |
| DI | Microsoft.Extensions.Hosting |
| 網路偵測 | System.Net.NetworkInformation + WMI |
| 路由管理 | Windows `route` 命令 |
| 設定儲存 | System.Text.Json |

```
src/SmartNetworkHelper/
├── Models/          # NetworkAdapter, NetworkRoute, AppSettings
├── Services/        # NetworkDetection, RouteManagement, Settings, Monitor
├── ViewModels/      # MainViewModel, NetworkAdapterViewModel, RouteRuleViewModel
├── Views/           # MainWindow.xaml
├── Converters/      # BoolToColor, InvertedBoolToVisibility, SpeedFormat
├── Helpers/         # AdminPrivilege, IpAddress
└── Resources/       # Styles.xaml（深色主題）
```

## 注意事項

- 套用路由後，若重新啟動電腦，路由設定會消失（未設為永久）。如需永久路由，可在規則中勾選「永久」選項（預設為工作階段路由）。
- 若公司網路使用 VPN，VPN 連線後可能覆蓋路由設定，需重新套用。
- 清除路由會移除程式設定的所有路由，恢復 Windows 預設路由行為。

## 授權

MIT License
