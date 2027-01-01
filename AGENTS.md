# 協作共識（給所有在這個 repo 工作的 AI 和人）

這個 repo 由兩個 AI（Claude、GPT）輪流協助同一位使用者開發。這份檔案是雙方都要遵守的規則。
使用者在對話裡的指示永遠優先於這份檔案；改了共識就更新這裡。最後更新：2026-12-24（新版玩偶王國開始施工，恐怖元素限制只留給舊作）。

## 1. 現在在做什麼

- 橫版試玩以[粉寶與毛球 v0.8](docs/design/TOY_SIDE_DUO.md)優先。入口 SideBySide，開發與示範只做 2D。GPT 做雙角色與整合，Claude 維護 SideTrial 玩法。舊原型規則僅適用各自場景。

- **主線形式（使用者 2026-12-30 定案）：以家為中心，一章一區**，見[主線形式與成長](docs/design/TOY_SIDE_MAINLINE.md)。

- **玩偶王國開場先讀[禮物盒與遺落的包裝間 v0.6](docs/design/TOY_OPENING.md)**。小禮盒落地、E 掙脫、回到貨架光洞、揭露王國。已試玩[第三人稱操作](docs/design/TOY_CAMERA_INPUT.md)。本輪先記錄設計，尚未施工。

- [整體企劃](docs/design/KINGDOM_GAME_PLAN.md)與[玩偶王國關卡設計](docs/design/TOY_KINGDOM_LEVEL_PLAN.md)保留章節脈絡。Claude 負責玩法，保留[第一圈灰盒](docs/design/TOY_FACTORY_GREYBOX.md)作對照。GPT 負責美術與動畫。下面的唯一入口及三球規則只適用既有原型。

- **主要專案：`pet-prototype/`**（Unity 2022.3.18f1、URP 14）。三顆陶土球＋噬光獸（毛球）的玩法原型。
- **唯一入口：`pet-prototype/Assets/Scenes/PetPrototype.unity`**，從工坊開始（2026-12-22 整合，舊的試玩副本場景都刪了）。用 1.7 倍鏡頭和最新西部（V4.2＋V4.3＋V4.4，`PetRedEarth.UseLatestWest`）。導覽：[pet-prototype/README.md](pet-prototype/README.md)。
- 設計文件：
  - [被遺棄的國度｜舊玩偶王國與拼布兔](docs/design/ABANDONED_KINGDOM_V0_1.md)。GPT 做主角外觀，選單「PetProto/拼布兔預覽」獨立看模型，正式玩法仍用三球。
  - [工坊第三人稱試玩](docs/design/WORKSHOP_THIRD_PERSON_TRIAL.md)（2026-12-22，測試中）：Editor 裡按 F9 開關，**預設關閉**，正式鏡頭不變。第三版（2026-12-23）鏡頭距離固定、只看場所遠近，擋住的牆收起來；工坊放大成 11×10 m（正式版也一起放大），工坊補景由使用者指定 Claude 做。
  - [工坊鏡頭與教學演出](docs/design/WORKSHOP_CAMERA_STUDY.md)。GPT 負責 ClayGait.cs 和 PetTrio.cs 的外觀動作。2026-12-22 使用者選 C（1.7 倍），已套進正式版，A/B/C 切換拿掉。
  - [西部 V4.3 施工單與兩張圖](docs/design/WEST_V43_HANDOFF.md)。2026-12-22 已併入正式場景；廣場的轉鏡頭取消，谷口東岩壓低。
  - [西部 V4.2 六層圖與交接](docs/design/WEST_V42_HANDOFF.md)。2026-12-22 已併入正式場景。GPT 河段檔案裡的改動仍用旗標包住，GPT 有空請看過。
  - [給 Claude 的西部鏡頭試玩副本交接單](docs/design/WEST_CAMERA_PLAYTEST_CLAUDE.md)（2026-12-20 結案：維持原版鏡頭，見下方「鏡頭」）。
  - [docs/design/REGION_01_RED_EARTH_PLATEAU_V0_1.md](docs/design/REGION_01_RED_EARTH_PLATEAU_V0_1.md)：赤土高原、傳火、BOSS 戰。
  - [docs/design/CLAY_TRIO_AND_MOFU_V0_1.md](docs/design/CLAY_TRIO_AND_MOFU_V0_1.md)：三球、噬光獸、養成。
- `unity/`（《牧羊人》Case01、戰鬥、異常街道）**暫停中**，沒被要求就不要動。

## 2. 分工與輪流

- **工作前先 `git pull`，做完就 commit、push。** 不要讓改動在本機放好幾天。
- **兩邊不要同時改同一批檔案。** 一邊做完推上去，另一邊 pull 了再開始。
- **誰有那段對話，誰負責那個功能**，另一邊只看、不改，除非使用者交代。
- 發現對方的問題：寫進 commit 訊息或文件的「待處理」，或告訴使用者，不要直接大改對方正在做的東西。
- 改了玩法或決定，**同一個 commit 裡更新設計文件**，另一邊才讀得到。

### 2.1 赤土高原：照區域分工（使用者 2026-12-17）

依[全域概念圖 V2](docs/images/pet-prototype/red-earth-atlas-v2.png)（設計文件 §13.1）的十個小區分。位置以照實機重畫的 [V3](docs/images/pet-prototype/red-earth-atlas-v3.png)（§13.1b）為準。
下表只列玩法和邏輯的區域分工。所有區域的美術由 GPT 負責，跨區的操作、相機與碰撞調整先跟 Claude 協調。

| 小區 | 負責 |
|---|---|
| 01 陶匠工坊（含隧道、出洞過場、洞口）、02 斷崖小徑（含觀景台） | **Claude** |
| 03 逆流瀑潭、失色河全段（跳石渡口、造筏灘、釣魚棧橋、木筏、瀑布攀登、滑翔） | **GPT** |
| 04 長影村、05 壁畫谷 | **Claude** |
| 06 金色草原、07 暮星花原、08 斷崖高台 | 暫定 **Claude**，開工前再跟使用者確認 |
| 09 紅河谷、10 緋鹽湖 | 暫定 **GPT**（都是水域），開工前再跟使用者確認 |

- **區域交界**（例如河岸的草、村子靠棧橋那一側）：歸「玩法在那裡發生」的人。不確定就寫進「待處理」問對方，不要直接改。
- **美術改由 GPT 負責（使用者 2026-12-17）**：上表的分區現在只管**玩法和邏輯**。所有區域（包括 Claude 的 01/02/04/05）看得到的東西都歸 GPT，
  包括岩壁、岩石、植物、房子的 Blender 模型、擺放、配色和手繪裝飾。
  - Claude 負責：玩法、角色操作、相機、互動和狀態、地形高度和碰撞（坡道、平台、能不能走或跳）、給美術用的擺放資料和匯出工具、測試。
  - Claude 先用灰盒把玩法做到能玩，碰撞和互動放在固定的物件上，外觀留成可替換的子物件，GPT 再把它做好看。
  - **01/02 的底稿**：Claude 做的分層岩壁、岩堆、崖邊暮星花和藤蔓已經 commit，GPT 可以直接改或重做。說明在下面「01/02 美術底稿」。
- **地圖改成建模的原則**：地形高度（`PetRedEarth.Height`）繼續負責高低和碰撞；看得到的崖壁、岩層、樹、石頭、房子換成 Blender 模型。
  整片地形不搬進 Blender，路線和坡道才改得快。

### 2.2 檔案歸屬

- **GPT（橫向畫面對照）**：SideBySide.unity、GiftShelfStudy.Side.cs、GiftShelfStudy.Layers.cs、NearPaper.shader、SideDispatch、SidePillow、PillowMotion、DispatchDistance 和 DispatchProps。負責畫面、動畫和後續整合。
- **Claude（橫向玩法試作）**：依[試玩交接](docs/design/SIDE_PLAY_HANDOFF.md)新增 SideTraversal 場景、ToyFactory/SideTrial/ 及對應測試。保留原 3D 場景。

- **01-C 停擺的升降井（救毛球）**：`GiftShelfStudy.Rescue.cs`、`Tests/EditMode/SideRescueTests.cs`，[玩法說明](docs/design/TOY_SIDE_RESCUE.md)。Claude 管玩法。
  2026-12-29 起由 GPT 依[美術交接單](docs/design/TOY_SIDE_SHAFT_ART_HANDOFF.md)做美術，期間 Claude 不改 `Rescue.cs`。包裝間只有粉寶，毛球在這間救出後才同行。
- **Claude（橫版開場，試驗中）**：`GiftShelfStudy.Opening.cs`、`GiftShelfStudy.HeroLight.cs`（包裝間只靠粉寶照亮，已選定）、`GiftShelfStudy.Dust.cs`（灰塵）、`GiftShelfStudy.RoomLight.cs` 和 `RoomPaper.shader`（其他室內房間的光，先用在升降井）、`OpeningLight.shader`、`Tests/EditMode/SideOpeningTests.cs`，[說明](docs/design/TOY_SIDE_OPENING.md)。SideBySide 按 F3，還沒接進正式流程。使用者確認有感覺之前先不要做美術。
- **Claude（開始畫面，使用者 2026-12-31 定案，先不再改）**：`GiftShelfStudy.TitleWeb.cs`、`Resources/Cozy/KingdomWeb/`、`tools/art/title/`、`Tests/EditMode/SideTitleTests.cs`，[說明](docs/design/TOY_SIDE_OPENING.md)。使用者 2026-12-31 請 Claude 畫。`GiftShelfStudy.Title.cs` 的選單和標題字沿用 GPT 的。
- **Claude（塞東西變身體，試驗中）**：`GiftShelfStudy.Stuffing.cs`、`GiftShelfStudy.StuffRoom.cs`、`GiftShelfStudy.StuffThings.cs`、`Tests/EditMode/SideStuffingTests.cs`，[說明](docs/design/TOY_SIDE_STUFFING.md)。SideBySide 按 F4 進去，只在這間有效。使用者確認好玩之前先不要做美術。
- **Claude（後面六間的第一版美術，使用者 2026-12-31 指定，之後還會優化）**：`GiftShelfStudy.Dress.cs`、`GiftShelfStudy.Town.cs`（玩偶聚落，2027-01-01 起當優化樣板）、`Resources/Cozy/Rooms/`、`tools/art/rooms/`、`Tests/EditMode/SideDressTests.cs`、`Tests/EditMode/SideTownTests.cs`，範圍是配重房、王國外廊、上層貨架、分流室、玩偶聚落、填充工坊，[說明](docs/design/TOY_SIDE_ROOMS.md)。升降井仍由 GPT 做。
- **Claude（包裝間路面、近景分層與打擊回饋）**：`GiftShelfStudy.Threads.cs`、`GiftShelfStudy.Depth.cs`、`GiftShelfStudy.Impact.cs`、`GiftShelfStudy.Pads.cs`（彈跳墊的位置和碰撞）、`GiftShelfStudy.Air.cs`（整間共用的氣流）、`Tests/EditMode/SideAirTests.cs`。圖集 `tools/art/packing/TableThreads.svg`、`TableFrame.svg` 是灰盒，2026-12-29 起由 GPT 依[美術交接單](docs/design/TOY_SIDE_PACKING_ART_HANDOFF.md)重畫，期間 Claude 不改包裝間。2026-12-31 使用者改請 Claude 做「斷桌到縫紉機」的畫法樣板（`tools/art/packing/bench/`、`Resources/Cozy/Bench/`），同日再推到整間（`GiftShelfStudy.Redraw.cs`、`Resources/Cozy/Room/`、`Tests/EditMode/SideRedrawTests.cs`），做法見交接單最後一節。使用者已認可，這間先不再改。

- **GPT（獨立美術試看）**：[禮物貨架](docs/design/GIFT_SHELF_STUDY.md)使用 GiftShelfStudy 場景、同名腳本、GiftShelf.fbx、GiftPaper.shader 和 tools/blender/gift_shelf/。原灰盒仍由 Claude 維護。

**大家共用的檔案**：要改的話，改小、在 commit 訊息寫清楚「動了共用的什麼、為什麼」，對方 pull 後會看到。

- `PetRedEarth.cs`（地形高度、全域常數、`Build` 的呼叫順序）、`PetRedEarth.Ground.cs`、`PetRedEarth.Prepare.cs`、`PetRedEarth.Flora.cs`
- `PaintedWorld.cs`（`Dress`、`BuildWorld`、地面重新上色、共用的 `ClearSite`…）、`PaintedWorld.Highland.cs`、`PaintedWorld.Horizon.cs`、`PaintedWorld.Region.cs`
- `PetRiver.Carve`（河道挖地形，GPT 為主）
- `PlateauStudy.cs` 的共用工具（`Form`、`Flush`、`Paint`…）
- `PlateauGouache.shader`、`CozyToon.shader`、`PetGame.cs`、`PetTrio.cs`
- `tools/blender/red_earth/`（共用的紅砂岩）：可以新增變體；改既有模型的外型要先講

**各自的檔案**：

- **GPT**：[V4.4 地貌副本與分工](docs/design/WEST_V44_NATURE.md)、`PetRedEarth.WestV44.cs`、`PaintedWorld.WestGrove.cs`、`tools/blender/west43/`、`PetRiver.cs`、`PetGame.River.cs`、`RiverFlow.cs`、`RiverLeap.cs`、`RiverWorks.cs`，以及拆出來的 `PaintedWorld.River.cs`
- **Claude**：`PetRuins*.cs`、`PetGame.Ruins.cs`、`PetGame.WorkshopGuide.cs`、`PetTunnel.cs`、`PetGame.Tunnel.cs`、`PetGame.CaveTumble.cs`、`PetMural.cs`，
  `PetRedEarth.Mouth.cs`、`PetRedEarth.Village.cs`、`PetRedEarth.MuralValley.cs`、`PaintedWorld.Lookout.cs`，
  `PetRedEarth.Crevice.cs`、`PetGame.Crevice.cs`、`PetGame.CellarPuzzle.cs`、`PetFuse.cs`、`tools/blender/fire_cellar/`（02 斷崖小徑的小副本：守火窟，模型也由使用者 2026-12-18 指定 Claude 做），
  `PetChest.cs`、`PetGame.Chests.cs`、`tools/blender/chests/`（寶箱：使用者 2026-12-18 指定 Claude 做模型），
  `PetRedEarth.WestV42.cs`、`PetRiver.WestV42.cs`（灰盒的彎河道）、`PetGame.WestV42.cs`、`Tests/EditMode/WestV42Tests.cs`（西部 V4.2），
  `PetRedEarth.WestV43.cs`、`Tests/EditMode/WestV43Tests.cs`（西部 V4.3），
  `PetGame.WorkshopHints.cs`、`Tests/EditMode/WorkshopHintTests.cs`（工坊一次性提示）、`Tests/EditMode/FormalMapTests.cs`（正式場景組合），
  `PetThirdPersonCamera.cs`、`PetGame.ThirdPerson.cs`、`PetRuins.ThirdPerson.cs`、`WorkshopScreens.cs`、`Tests/EditMode/ThirdPersonTests.cs`（工坊第三人稱試玩）
- **01/02 美術底稿（Claude 做的，美術已交給 GPT）**：
  - `PaintedWorld.Lookout.cs` 的這幾個方法：`DressCliffPath`、`DressRampPaths`、`DressMeadows`、`DressRims`。
  - `tools/blender/cliff_path/`：`build.py` 產生 `Resources/Cozy/CliffPath.fbx`，讀同一個資料夾的 `anchors.json`。
  - `Editor/CliffPathAnchors.cs`：選單「PetProto/Export cliff path anchors」，從地形高度算出崖邊、坡道邊和岩堆的位置。
    地形改了要重跑它，再重跑 build.py。這個匯出工具歸 Claude。
  - `PetRedEarth.CliffPathOutcrops`（在 `PetRedEarth.Mouth.cs`）：岩堆的位置清單。
  - 這幾份 GPT 可以直接改。
- **Claude（玩偶王國灰盒，2026-12-24 雙靈手可試玩）**：`Scenes/ToyFactoryGreybox.unity`、`Scripts/ToyFactory/`、`Tests/EditMode/ToyFactoryTests.cs`、`Tests/EditMode/ToyFactoryKeyboardTests.cs`
- 新區域開工時，開新的 partial 檔（例如 `PetRedEarth.Savanna.cs`、`PaintedWorld.Savanna.cs`），寫進上面的清單。

### 2.3 拆檔案（2026-12-17 已完成）

`PetRedEarth.cs` 和 `PaintedWorld.cs` 已照區域拆成 partial class。只搬程式、沒改邏輯，截圖對照畫面不變，測試全過。

| 原檔 | 拆成 |
|---|---|
| `PetRedEarth.cs` | 本檔留地形高度、常數、`Build`；`.Ground.cs`（地面、遠景、草）；`.Flora.cs`（岩壁模型擺放、樹、石頭、小工具）；`.Mouth.cs`（洞口）；`.Village.cs`（聚落）；`.MuralValley.cs`（壁畫谷的小東西） |
| `PaintedWorld.cs` | 本檔留 `Dress`、`BuildWorld`、地面重新上色、共用工具；`.Highland.cs`（通用的草、石、樹）；`.Horizon.cs`（鹽湖盆地、遠方崖壁）；`.Lookout.cs`（觀景台、洞口）；`.River.cs`（`DressStream`、`RiverBanks`）；`.Region.cs`（整區測距圖） |

GPT pull 之後再繼續，之後各改各的 partial 檔。共用檔裡的一大段如果明顯屬於某一區，拆到那一區的檔案再改。

## 3. 設計規則（使用者定的）

- **先玩法、後美術**；先做到能玩，再談好不好看。
- **奇幻魔法世界。** 有信仰的表達但不說教；魔法用詞可以正常用。
- **不放民間宗教的東西**（神桌、香爐、財神、石堆祭壇）。
- 「暗房間裡不放嚇人的人偶」只適用舊作。新版玩偶王國可以黑暗、悲傷、壓抑，甚至略帶詭異（使用者 2026-12-24），程度留到正式美術設計時討論。
- **橫版室內場景的光**：暗但看得穿，背景不模糊、不加霧，靠粉寶照亮，空氣中飄灰塵。見[室內場景的光與空氣標準](docs/design/TOY_SIDE_INDOOR_AIR.md)（使用者 2026-12-31 定案）。戶外另訂。
- **橫版美術**：兩邊畫風可以不同，都要守[美術共同原則](docs/design/TOY_SIDE_ART_PRINCIPLES.md)（使用者 2026-12-31）。GPT 先用升降井試畫，期間 Claude 不改 `GiftShelfStudy.WellArt.cs` 和升降井的圖。
- **失序＝灰色、沒有顏色**；異域＝一整塊區域的失序。
- **鏡頭**：不要大幅度、頻繁切換（會暈）。固定斜俯視鏡頭從西南看，高的東西會擋住它東北邊。
  - 2026-12-22 使用者定案：工坊和高原都用放大 1.7 倍的鏡頭（`PetGame.WorkshopFov`／`HighlandFov`），朝向、距離、滾輪範圍不變。壁畫谷**不再推近、也不轉角度**。只有隧道、出洞過場、河上才另外控制鏡頭。
  - **設計地圖和障礙時要先想鏡頭**：高的岩壁、樹冠、房子放在路的東北邊會擋住角色和下一個目標。路線的下一個目標盡量落在畫面看得到的方向，或用遠處的火光、高地標提示。
  - **主角被擋住時不畫輪廓**（使用者 2026-12-22：全部拿掉，包括渡口和谷口的舊輪廓）。遮擋要怎麼處理，之後再跟使用者討論，先不要自己加。
- **世界要多樣**：不是所有東西都是陶土。
- **毛球不吐火**（攻擊是光球或魔法），**也不幫玩家解謎**。
- **蓄力跳只顯示 E 下方的進度條**。大致朝向選定落點，距離決定蓄力時間，滿格後放開跳到定點。不要加星星、拋物線或虛線圓。
- 使用者主要玩手機遊戲，改操作前先說明。
- 介面文字、設計文件、給使用者的回覆都用**繁體中文**。

## 4. 程式

- 命名要看得懂。區域變數可以短，但類別、欄位、方法、參數用完整的英文單字。
- 一行不超過約 140 字。一個檔案超過約 800 行，就拆成 `partial class` 或新類別。
- 關鍵的數字（位置、距離、時間）寫成有名字的常數，旁邊註解為什麼是這個值。
- 註解寫「為什麼」，不要重述程式在做什麼。中英文都可以。
- 改到別人的舊程式時順手整理那一段就好，**不要整檔重寫能跑的程式**。
- 場景多半是程式蓋出來的。新功能先用灰盒；碰撞、互動、狀態放在穩定的物件上，外觀做成可替換的子物件。

## 5. 美術

- 模型用 Blender 腳本產生，原始腳本放在 `tools/blender/<名稱>/build.py`，匯出到 `pet-prototype/Assets/Resources/Cozy/`。
- 顏色寫在頂點色上。Blender 的色彩屬性是線性的：sRGB 色碼要先轉線性，匯出時用 `colors_type="SRGB"`。
- 手繪風格以 `PlateauGouache.shader` 和目前高原的配色為準。
- 外型還沒定案的角色（例如噬光獸一階），等使用者給參考再做。

## 6. Git

- **只 commit 跟這次工作有關的檔案**，一個一個列路徑，不要 `git add -A` 或 `git add .`。
- **不要 commit**：
  - 檢查用的截圖（`pet-prototype/` 根目錄那些 png）和影片。要放進文件的圖，挑幾張放到 `docs/images/` 就好。
  - 超過約 5 MB 的模型或原始檔（.blend、.glb），除非使用者同意。
  - `Library/`、`Temp/`、`Logs/`、`*.blend1`、`__pycache__/`。
- 不要 force push、`reset --hard`、`clean`，不要改寫歷史。
- commit 訊息用英文，格式 `feat(pet-prototype): ...`、`docs(...)`、`fix(...)`。

## 7. 測試

- commit 前跑 EditMode 測試（`pet-prototype/Assets/Tests/EditMode`），全部通過才推。
- Unity 開著專案時不能跑 batchmode，先關掉或請使用者關。
- 使用者想先玩到手感：先確認能編譯、能走完，再請使用者試玩；感覺確認後再補完整測試。
