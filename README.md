# MappingTheRealm（繁中服移植版）

規劃路線並自動移動角色，支援步行、飛行，以及前往其他區域。Questionable 用它來移動。

這是 [PunishXIV/MappingTheRealm](https://github.com/PunishXIV/MappingTheRealm) 的非官方移植版，供繁體中文版 FFXIV 使用。所有插件的安裝方式和說明請看[插件總覽](https://github.com/lilasrepo/DalamudPlugins#readme)。

## 功能

- 自動走路或飛行到地圖旗標、目標或指定地點
- 把傳送、都市傳送網和區域出口組合成一條路線
- 預覽路線與預估時間
- 提供導航功能給其他插件使用

## 安裝

1. 在遊戲內輸入 `/xlsettings`，切到「實驗性功能」分頁。
2. 在「自訂插件存放庫」貼上下面的網址，按 **+**，再儲存。

   ```
   https://raw.githubusercontent.com/lilasrepo/DalamudPlugins/main/pluginmaster.json
   ```

3. 輸入 `/xlplugins`，搜尋 **MappingTheRealm** 並安裝。

## 使用方式

安裝後依畫面完成首次設定，之後輸入 `/mtr` 開啟視窗。第一次進入某個區域時要先建立導航資料，請稍等一下。

| 指令 | 說明 |
|---|---|
| `/mtr` | 開啟主視窗 |
| `/mtr find <文字>` | 搜尋目的地 |
| `/mtr flag` | 前往地圖旗標 |
| `/mtr moveflag` | 走到地圖旗標 |
| `/mtr flyflag` | 飛到地圖旗標 |
| `/mtr movetarget` | 走到目前選取的目標 |
| `/mtr stop` | 停止移動 |
| `/mtr rebuild` | 重建目前區域的導航資料（尋路異常時使用） |

**注意**：AutoDuty、Ice's Cosmic Exploration 等其他插件仍然需要 vnavmesh，兩個可以同時安裝。

## 繁中版差異

- 跨界傳送、未探索地圖區域和宇宙探索的傳送網等功能無法使用。

## 問題回報

請到 [DalamudPlugins 的 Issues](https://github.com/lilasrepo/DalamudPlugins/issues) 回報，**不要回報給原作者**。

## 原作者與授權

- 原作者：Knightmore
- 原始 repo：[PunishXIV/MappingTheRealm](https://github.com/PunishXIV/MappingTheRealm)
- 授權依原始 repo 為準，著作權屬於原作者。
- 使用第三方插件可能違反遊戲規範，請自行評估並承擔風險。

---

**English**: Unofficial port of [PunishXIV/MappingTheRealm](https://github.com/PunishXIV/MappingTheRealm) for the Traditional Chinese FFXIV client. All original work belongs to its authors. Please report problems with this port [here](https://github.com/lilasrepo/DalamudPlugins/issues), not to the original authors.
