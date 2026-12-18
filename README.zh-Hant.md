[简体中文](README.md) · [繁體中文](README.zh-Hant.md) · [English](README.en.md)

[Steam 創意工坊](https://steamcommunity.com/sharedfiles/filedetails/?id=3846377586) · [GitHub](https://github.com/IEmaster/CigaretteTelephone) · [最新下載](https://github.com/IEmaster/CigaretteTelephone/releases/latest)

![cover](docs/cover-landscape.png)

# 菸草一鍵訂貨 1.4.1

**支援遊戲 1.0.1.5**

模組啟動時不再同步讀取 Unity 的語言設定。選擇「跟隨遊戲」時，會等遊戲載入語言資源後再更新文字。手動指定的語言可獨立生效。既有存檔中的解鎖項目、物品及待送訂單都會保留。

於王爾德處解鎖管道，電話訂貨，次日透過原版櫃檯交易收貨付款。

從哪裡開始？
訂閱並啟用後，依提示重新啟動遊戲。在王爾德的「菸草一鍵訂貨」頁籤購買菸草許可證，再分別開通供應商。許可證與每條管道的基礎費用各1000，實際費用遵循原版難度與王爾德好感抵扣規則。

- 菸草許可證：贈送一塊2×2菸草霓虹燈牌，出現在自家櫃檯。
- 國家菸草局 · 0316：每條640信用點，每條10包原版海明威香菸，相當於原版單包基礎價格乘10再打八折。
- 假菸販子 · 1124：每條320起，每條10包。每成功收貨10條，後續單價降10，最低每條200。

兩家獨立解鎖，分別取得原版排版名片與快捷撥號。櫃檯滿時保留贈送資格，下次讀檔或開門時補發。

訂貨與收貨

- 電話訂貨可選1條或5條，沒有自訂數量表單。下單不扣款，單價依確認時鎖定。
- 送貨員次日優先於一般顧客到店；打烊後訂貨仍於次日送達。
- 商品擺在顧客側櫃檯，選中後使用原版購買按鈕結算，由原版扣款並轉移所有權。
- 大訂單分批補貨，只計算實際成交數量；未收部分保留，提前遣散則改日再送。
- 未付款的整條不能拆封。購買後按兩下拆封取出單包，不可重新裝填或密封。
- 包裝視窗沿用原版定位：初次於點擊位置附近開啟，拖曳後記住該物品的位置。位置、封口狀態與剩餘內容物隨存檔保存。

假菸與霓虹燈牌
假菸沿用原版海明威物品、隱藏真假屬性與鑑定機制，主要靠防偽花紋辨別。優惠只累計實際付款取得的條數，不計尚未成交的訂單或擺貨。

燈牌放入展示櫃後，依原版普通燈牌75%候選機率吸引買菸顧客，受每日客流名額限制。同類燈牌不疊加，放在倉庫或銷售櫃檯不生效。

語言與存檔
支援簡體中文、繁體中文與英文，預設跟隨遊戲。可於遊戲模組選單中的本模組設定，將Language選為「繁體中文」，立即生效並更新現有模組物品文字。其他語言回退至英文，封面採中英雙語。

保留既有模組與物品ID、每份存檔的訂單。屬於本模組的舊9999聯絡人會遷移至0316，不覆蓋其他聯絡人。無需AI、網路權限或配套模組。

## GitHub 手動安裝

從 Releases 下載 ZIP，將內容解壓縮至 `Probably Stolen/Mods/CigaretteTelephone/`，確保 `manifest.xml` 和 DLL 直接放在該目錄中。在遊戲內啟用模組，依提示重新啟動。工坊訂閱和手動安裝擇一即可。

## 建置與測試

需要 Windows、PowerShell、Visual Studio Build Tools 的 C# 編譯器與已安裝的遊戲。建置時會從遊戲目錄參照遊戲、Unity 與 Harmony 組件，這些組件不隨專案散布。

```powershell
.\build.ps1 -GamePath "D:\SteamLibrary\steamapps\common\Probably Stolen" -Tests
```

可使用 `-CompilerPath` 指定編譯器。建置指令碼會將檔案輸出至 `package/`，執行原生權限掃描與程式模擬測試，然後產生 `dist/CigaretteTelephone-1.4.1.zip`。測試不會控制遊戲視窗。

`src/` 為原始碼，`tests/` 為測試，`package/` 為安裝內容。編輯 `localization/strings.json` 後，執行 `python tools/generate-localization.py` 再重新建置。請保留模組及物品 ID，以相容於既有存檔。

## 封面與圖庫

主封面採用16:9橫版；原正方形封面保留於工坊附加圖片。

[Original square artwork](https://raw.githubusercontent.com/IEmaster/CigaretteTelephone/main/docs/cover.png)
