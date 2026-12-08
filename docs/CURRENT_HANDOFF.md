> **2026-12-08 核心玩法分層（使用者 × Claude，方向已同意；優先閱讀）**：牧羊人的共通核心（照＝看見、定＝守護、牽＝引領；認識真實的人、不能強迫、交代是引領、遺憾可以存在但不能被抹去、信仰不說教）和每個委託自己的玩法分開。Case01 的核心是「**記得真實的她**」：失序＝抹除，用艾琳自己的痕跡分辨並超越母親的版本來錨定她的存在。下一步：**先凍結空間與美術打磨**，用灰盒驗證餐桌的核心謎題。見 [牧羊人的核心 × 每個委託的玩法](design/SHEPHERD_IDENTITY_AND_CASE_LAYERS_2026-12-08.md)（建立在 [核心玩法與能力 v1](design/CORE_LOOP_AND_ABILITIES_V1.md) 之上）。

> **2026-11-12 戰鬥方向更新（優先於下方歷史描述）**：探索與戰鬥統一**第一人稱即時施法／攻擊**，不再以固定第三人稱卡牌戰術鏡頭為正式方向。舊卡牌／AP／回合／三連／學派規則及程式**僅保留為非約束性參考與歷史 QA**，不可預設沿用；尚未決定哪些概念轉化或淘汰。新玩法先從玩家在 3D 空間中干預敵人與環境的行為設計，建立獨立 QA，不得破壞現有場景。詳見 [第一人稱即時戰鬥方向](FIRST_PERSON_REALTIME_COMBAT_DIRECTION_V0_1.md) 與 [Issue #11](https://github.com/Timothy1007/shepherd/issues/11)。**此為方向與規劃，尚非已實作。**

# 2026-11-13｜提燈 QA v0.8a：新版房子 v2 灰盒（開場＋一樓）（Claude；待使用者真人試玩）
文件：`docs/prototype/LANTERN_PROTOTYPE_V0_8A_QA.md`，截圖 `lantern_v0_8a/`；設計 `docs/level/CASE01_INVESTIGATION_AND_LAYOUT_V2.md`＋`case01_layout_v2.svg`；人物 `docs/story/case01_seventeenth_door/CASE01_CHARACTERS_AND_TONE_DRAFT_V0_1.md`。
- `LanternHouseV2.cs`：原點 (130,0,0)、×1.3；街道開場（門牌閃爍、`V2FrontDoor` 舉燈才開、進門後 `V2SealWall` 封門）；一樓店面／走廊／餐廳／廚房加建／側院；4 扇真的門（`V2Door`）；樓梯到封住的平台。借用住宅工具（`hpOrigin` 可切換）。
- `LanternAnomalyBlocker.ExtraProbes`（門洞兩側檢查點）。`LanternNav` 排除可開關的門。舊房子重建不再清掉 v2 的門與燈。
- 實際遊玩從 v2 門外開始（F1 重開場、F2 店面、F3 舊房子）；測試仍從舊房子開始。
- 測試只跑提燈篩選：EditMode 37/37、PlayMode 1/1。
# 2026-11-13｜提燈 QA v0.7a：客廳樣板＋月光與真的窗洞＋安全據點＋母親的筆記（Claude；待使用者真人試玩）
文件：`docs/prototype/LANTERN_PROTOTYPE_V0_7A_QA.md`，截圖 `lantern_v0_7a/`；設計依據 `docs/level/CASE01_HOUSE_LEVEL_DESIGN_V0_1.md` 第 10 節。
- 牆改成 `HWall` 通用切割（門洞＋`Win()` 窗洞，真的開口）；`Moon` 方向光；暗處環境光提高到看得到輪廓。
- 安全據點：`LanternGraybox.SafeRooms／SafeLamps／InSafeRoom`；`LanternEnemy.AvoidZone`；修好房間的吊燈常亮。
- 客廳樣板 `LanternLivingRoom.cs`（12 個互動、秘密 `LanternInspectable.Secret`、立燈 `LanternToggle.RequiresPower`）。
- 提示清單改成母親的筆記（Tab，`LanternPrototypeQA.NotebookOpen`）。
- 修正 `Ball()` 位置算兩次的 bug。
- 測試只跑提燈篩選：EditMode 35/35、PlayMode 1/1。測試副本因暫存資料夾被清掉而重建（`scratchpad\urp2`）。
# 2026-11-13｜提燈 QA v0.6：廢墟與家＋燈光對比＋失序體找路＋最終戰的燈與結局（Claude；待使用者真人試玩）
文件：`docs/prototype/LANTERN_PROTOTYPE_V0_6_QA.md`，截圖 `lantern_v0_6/`。
- 異域＝被遺棄的廢墟（shader `_RuinMap`：異域用 damaged_plaster／blue_plaster_weathered／dirty_tiles／old_planks_02 等貼圖）；家具改成「只存在於真實」＋異域防塵布；生活小物 24 件只存在於真實；異域碎塊、斷木、倒下的椅子、釘死的窗。門框、踢腳板、窗框、燈座。
- 修好線索 → 整個房間永久真實（`LanternReveal.AddRoom`，8 格盒子、從線索處擴散）。
- 燈光：沒電 ×0.1、有電 ×2.6＋暖色環境光；反撲熄燈直到這一波被打倒（`LanternFlow.WaveActive`）。
- 找路：`LanternNav`（執行時 NavMesh、`CalculatePath`）；附近但看不到的出生點（`LanternCombat.HiddenSpawnNear`）；卡住重生；不同樓層不能隔地板攻擊。
- 最終戰：`LanternBossRoom`（放大歪斜的客廳、4 個 `LanternSwitch`）；暗處傷害 ×0.1、2/3 與 1/3 熄燈；上方生命條、閃白、傷害數字；結局 `Phase.Ending`（回到真實的家 → 文字 → 結案卡）。
- 素材：Poly Haven CC0 新增 24 件模型＋6 組材質（約 91 MB，經使用者同意）。`LanternAssetImport` 改成保留嵌入材質名稱（版本 2）。
- 測試只跑提燈篩選：EditMode 32/32、PlayMode 1/1。
# 2026-11-13｜提燈 QA v0.5：CC0 材質與家具＋找路＋電箱＋生活互動＋近看系統（Claude；待使用者真人試玩）
文件：`docs/prototype/LANTERN_PROTOTYPE_V0_5_QA.md`（截圖 `lantern_v0_5/`）。
- 經使用者同意下載 Poly Haven CC0：15 組 2K 材質、14 件 1K 家具（116 MB，`Assets/Exploration/Lantern/Resources/PH/`，`SOURCES.md`）。`LanternAssetImport`（AssetPostprocessor）：`*_nor` 法線、`*_rough` 線性、模型不產生材質。`LanternReveal.MakePH` 與 shader 新增法線／粗糙度／`_AnomalyFromBase`（異域外觀由真實貼圖去飽和而來）。
- `LanternHouse` 重寫：每間房不同材質、`Model()` 放 CC0 家具（等比縮放到真實高度×家具倍率，雙狀態材質）、餐廳／後廚重排留通道、門牌、外圍地面與看不見的邊界、電箱（`FuseBox`→`HousePowered`）、`LanternToggle`（冰箱門、抽屜、窗簾、電視）、`LanternInspectable`（文件翻頁、照片翻面、物件旋轉）。
- `LanternFlow`：修好後先預警 1.6 秒（燈閃）才反撲；最後一個預警 1.2 秒後崩壞；`SkipToBoss()`＝F10。
- 測試只跑提燈篩選：EditMode 25/25、PlayMode 1/1。

---
# 2026-11-13｜提燈 QA v0.4：體感放大的兩層樓住宅＋修復線索與異域反撲＋最終戰（Claude；待使用者真人試玩）
文件：`docs/prototype/LANTERN_PROTOTYPE_V0_4_QA.md`（截圖 `lantern_v0_4/`），設計決策見 `docs/FIRST_PERSON_REALTIME_COMBAT_DIRECTION_V0_1.md` 第 0.6 節。入口不變；QA 現在從住宅玄關開始（F1）。
- `LanternHouse.cs`（`LanternGraybox` partial）：九區格局放大 ×1.4（`HouseScales` 1.25／1.4／1.6，F9 重建），樓梯斜板碰撞，二樓沿樓梯井走廊。五個線索（`LanternClue`：Focus／Restore／Place／Read）、`LanternReadable` 筆記。
- `LanternActions` 重寫：情境操作（左鍵射擊／丟出、E 抓取／復原／閱讀、Q 擬態錨定），子彈沿準心線（修正舊 `FindAimed<Component>` 會把牆的 Transform 當目標的 bug），穩定器能量。
- `LanternFlow`：修復計數（以已完成且未處理的線索計）→ 反撲（熄燈＋同樓層遠處生成，住宅最多 2 隻）→ 最後一個完成時崩壞 → 最終戰（`LanternBoss`、`LanternPhrase` 話語可射碎浮現溫暖句子；對白暫定）→ 結束。
- `LanternCombat`：掉落能量／記憶碎片、聚光讓失序體變慢、擬態錨定減速與擋光球、`AutoRespawn`／`RespawnMark`（住宅與最終戰不自動補怪）。
- 測試只跑提燈篩選：EditMode 21/21、PlayMode 1/1；舊套件未重跑。

---
# 2026-11-12｜提燈手感 QA 第三批：蛋形光＋聚光、程式合成音效、失序體與戰鬥測試場（Claude；待使用者真人試玩）
文件：`docs/prototype/LANTERN_PROTOTYPE_V0_3_QA.md`（含截圖 `lantern_v0_3/`）。入口不變；F6＝戰鬥場（x 20–44、z 0–24）。
- 光：shader 全域 `_ShepRevealForward`／`_ShepRevealShape`（前、側、後倍率＋每公尺變寬），平常往前偏的蛋形，按住 Space 聚光成錐形光束（走路 ×0.6）。
- `LanternAudio`（程式合成音效，暫用）、`LanternCombat`／`LanternEnemy`（失序體：追擊、0.75 秒前兆後撲擊、中距離光球、暈眩與破綻加倍、消散成永久穩定區、5 秒後重生；玩家生命、回血、倒下重生）。
- QA 期間 `RenderSettings.reflectionIntensity` 降為 0.25（離開時還原），避免暗色材質反光成亮輪廓。
- 測試只跑提燈篩選（`-testFilter Shepherd.Exploration.Tests.LanternPrototype`）：EditMode 15、PlayMode 1。**這一輪未重跑舊房子／正式 Demo 的全套測試**（使用者要求；本輪未改共用程式）。

---
# 2026-11-12｜提燈手感 QA 第二段：光圈修正＋左手提燈／右手穩定器＋射擊、牽引、復原（Claude；待使用者真人試玩）
文件：`docs/prototype/LANTERN_PROTOTYPE_V0_2_QA.md`（含截圖 `lantern_v0_2/`）。入口不變：`Shepherd/Prototype/提燈手感 QA`。
- **光圈**依使用者回饋改成以燈為中心、外圈 1.9 m、越遠越淡；光邊改成細柔光。射擊撞擊點與已復原處各是額外的現實泡泡（shader 全域 `_ShepRevealExtra[8]`：前 4 格暫時、後 4 格永久）。
- **雙手**：左手提燈、右手穩定器（1/2/3 或滾輪切換射擊／牽引／復原；左鍵使用、右鍵蓄力丟出）。F1–F4 傳送走廊／客廳／廚房／亮房間。
- **場景**擴建廚房（藍坐墊椅子→椅腳凹痕、木箱、倒下的凳子）、異域牆後的儲藏室（舊照片）、亮房間練習靶；客廳角落高櫃改為可復原。物理在 QA 期間用 `Physics.simulationMode = Script`，離開時還原。
- **測試**：`LanternPrototypeTests` 9 項（新增復原、牽引＋放對、射擊開牆、打中練習靶）；URP 下 EditMode 425/425、PlayMode 20/20。**不代表手感驗收**。
- **已修正的坑**：編輯器模式（測試／截圖）不會自動呼叫 OnDestroy，QA 暫時改成手動的物理模擬模式曾被存進 `DynamicsManager.asset`，讓其他 PlayMode 測試的物理門不動。現在只在編輯器模式切換，並由測試 TearDown 與截圖明確呼叫 `Shutdown()` 還原（TearDown 會檢查）。

---
# 2026-11-12｜URP 正式切換＋提燈手感 QA 第一段（Claude；待使用者真人試玩）
文件：`docs/prototype/LANTERN_PROTOTYPE_V0_1_QA.md`（含截圖）、`docs/rendering/URP_MIGRATION_TEST.md`、設計方向 `docs/FIRST_PERSON_REALTIME_COMBAT_DIRECTION_V0_1.md` 第 0 節。
- **專案已改用 URP 14.0.10＋Linear 色彩空間**（`Assets/Settings/Rendering/ShepherdURP*.asset`：Forward+、HDR、柔和陰影、SSAO）。程式建立的材質一律經 `ShepherdShading`（Standard／URP Lit 雙管線相容）。Case01 Triplanar shader 補 URP SubShader。重新套用設定：選單 `Shepherd/Rendering/套用 URP 設定`。
- **提燈手感 QA**：`Shepherd/Prototype/提燈手感 QA`（場景 `Assets/Exploration/Scenes/LanternPrototypeQA.unity`）。灰盒三空間（暗走廊→暗客廳＋書櫃隔牆後角落→亮房間）。提燈光圈內顯示真實、光圈外顯示異域（`LanternReveal` shader：雙狀態／只存在真實／只存在異域，交界光邊，異域輕微扭動）。第一人稱右手提燈（疊加鏡頭不穿牆、會擺動）、低頭看得到身體、走路晃動。操作：F 提燈、Q 光圈 2.2/3/4 m、1/2/3 傳送、B 晃動、F5 FOV、R 重置、F12 數值。
- **尚未做**：蓄力攻擊／牽引／復原（第二段）、手機按鈕（第三段）、正式美術。舊卡牌戰鬥未動。
- **測試**：新增 `LanternPrototypeTests` 5、`LanternPrototypePlayModeTests` 1；URP 下 EditMode 421/421、PlayMode 20/20。**不代表手感或美術驗收**。

---
# 2026-11-12｜全屋重製 v2：九區新平面＋新客廳可玩 QA（Claude；待使用者真人美術驗收）
文件：`docs/story/case01_seventeenth_door/CASE01_HOUSE_REBUILD_V2_PLAN_AND_QA.md`；平面圖、Blender 參考圖、Unity 對照截圖在 `house_rebuild_v2/`。
- **入口**：`Shepherd/Case01/全屋重製 QA`（場景 `Assets/Exploration/Scenes/Case01HouseRebuildQA.unity`）。與舊 R3／Phase 1.8／1.9／沉浸式住宅 QA 完全分開，不呼叫舊建築 builder、不放舊家具。
- **新客廳**：Blender 程序重建（厚牆、壁爐凸牆＋凹室、上下拉窗、四片嵌板門、踢腳線／掛畫線／天花線板／天花圓花、逐片地板、鑄鐵壁爐＋磁磚、鍍金鏡、書一本一本、天鵝絨沙發、翼背椅、車削腳茶几、暖氣片、窗簾、地毯）＋ 26 組 PBR 材質（albedo／法線／金屬光滑度）；即時燈＋柔和陰影、反射探針、QA 專用畫面後製。
- **操作**：1／2／3 步速、F5 FOV、F7 眼高、F 手電筒、L 環境燈、K 吊燈、G 曝光、E 拿起合照、R 回入口、F12 除錯。
- **限制**：合照仍是暫用（風格化人偶的遠景背影）；程序建模不到手工美術水準；未用烘焙光照（CPU 烘焙有 UV 重疊黑斑、燈需即時開關）；其他八區待客廳通過驗收再擴建。
- **測試**：新增 `Case01RebuildTests` 4、`Case01RebuildPlayModeTests` 1；EditMode 416/416、PlayMode 19/19。**不代表美術驗收**。

---
# 2026-11-12｜第十七號門高完成度沉浸式住宅探索 QA：已實作（Claude；待使用者真人試玩）
文件：`docs/story/case01_seventeenth_door/CASE01_IMMERSIVE_HOUSE_QA.md`；截圖 `immersive_house/`。
- **入口**：`Shepherd/Case01/沉浸式住宅探索 QA`（獨立場景 `Assets/Exploration/Scenes/Case01ImmersiveHouseQA.unity`）。範圍：前門 → 玄關 → 客廳 → 樓梯 → 二樓走廊（R3 正常狀態，連續可走）。
- **移動**：慢走 1.2／正常 1.5（預設）／較快 1.8 m/s（1／2／3 或 F6），加減速 6 m/s²、Shift 快步 ×1.45；輕微步態（上下 8 mm），停下靜止，B 可關。FOV 55°／眼高 1.58 m 仍是候選（F5／F7）。
- **照明**：吊燈大幅調暗，改由壁爐、檯燈、電話桌小燈、門玻璃冷光、三盞壁燈提供主光；手電筒 F（跟視線、光斑、柔和陰影、近距收光、三段強度 X）；環境亮度 L。
- **合照近看**：E 拿起 2048×1536 的瑪格麗特與艾琳十七號門前合照（Blender Cycles 算圖＋做舊），可以放大 3.5×、拖曳、翻面看鉛筆字、P 切換異常候選，E 放回。共用檢視架構 `Case01Inspector`。
- **陳設**：Blender 程序新模型（鞋、靴、大衣、傘、鑰匙碗、信、杯、遙控器、抱枕、報紙、壁燈、手電筒、欄杆柱、起步柱、扶手、壓毯棍）＋樓梯長毯；全部自製，沒有第三方素材。
- **測試**：新增 `Case01ImmersiveHouseTests` 7、`Case01ImmersiveHousePlayModeTests` 1。**batchmode，不代表沉浸感通過**。
- **未達成品**：合照人物是風格化人偶；牆地天花與樓梯本體沿用舊件；沒有烘焙光與後製；小物件近看細節有限；沒有實機錄影（沒有 Recorder／ffmpeg）。正式 Demo、其他 QA、戰鬥未動。

---
# 2026-11-11｜Issue #7 現實校正 × 沉浸式操作 QA：已實作（Claude；待使用者真人試玩）
文件：`docs/story/case01_seventeenth_door/CASE01_REALITY_CORRECTION_QA.md`；對照圖 `reality_correction/`。
- **入口**：`Shepherd/Case01/現實校正沉浸式玩法 QA`（獨立場景 `Assets/Exploration/Scenes/Case01RealityCorrectionQA.unity`）。沿用 Phase 1.9 R3 住宅；玩法在一樓廚房＋後廚（局部失序區域）。P 直接到廚房門口。
- **玩法**：倒下的高櫃擋住後廚拱口（真碰撞）→ 左鍵瞄準校正，暫時直立 5 秒（3～8 可調）→ 後廚照片＋地上椅腳凹痕＝維持條件 → 右鍵牽引藍坐墊椅子（繞玩家、被牆擋、落點框紅／綠／金、Q 取消、滾輪遠近）→ 放上凹痕再校正＝局部穩定。倒下／立起前檢查路徑，絕不壓人；椅子在路徑上會被推開；R 重置；正常區域沒有校正鍵與準星。
- **測試**：新增 `Case01CorrectionTests` 8、`Case01CorrectionPlayModeTests` 1，全套 EditMode 405/405、PlayMode 17/17。**batchmode，不代表沉浸感通過**。
- **未解**：櫃子／椅子借既有模型；合成音效；沒有灰塵／物理；牽引高度固定；手感參數需真人調。正式 Demo、其他 QA、戰鬥未動。

---

# 2026-11-10｜Phase 1.9 整體關卡與異域美術重構 QA：已實作（Claude；待使用者真人第一人稱驗收）
結果：`docs/story/case01_seventeenth_door/CASE01_PHASE1_9_LEVEL_ART_QA_RESULTS.md`；圖 `phase1_9/`。commits 09c8872／0b4e31f／fd3ded8／82b2384＋文件。
- **入口**：`Shepherd/Case01/Phase 1.9 整體關卡與異域美術重構 QA`（獨立場景 `Assets/Exploration/Scenes/Case01Phase19QA.unity`，進 Play；R3，從前門內開始）。E 開關門／調查；F1 前門、**F2 1.9↔1.8 R2**、F3 H0～H3、**M 夾層（S40）**、**Y 夾層核校正前／後**、**K 中庭（S50，自由走、不開戰）**、**T 圖文巡覽（近距離逐件）**、F4～F12／L 同 1.8。量測與截圖：`Phase 1.9 截圖與量測`。
- **住宅 R3**＝R2 動線，拿掉前門後的第二道內門（直接進玄關），廚房以 x7.0 拱口隔出後廚。**門**：門板＝門洞 −2 cm×2、高 2.18 m，嵌板門模型＝碰撞，開到 88° 停；6 扇門兩側可開、開著不和任何東西重疊。
- **夾層**「被折疊的住宅記憶」：住宅地板／壁紙／線腳（冷色）、五扇嵌在牆上歪斜的嵌板門（核校正後在牆面內轉正）、倒掛進天花板的折疊樓梯、錯置的上下拉窗、黃銅錨線、黃銅門牌與搪瓷牌；佔位斷線撤除；核、Portal、熱區照舊。
- **中庭**「被拆解又重組的都市內庭」：磚牆、掛牆／側轉的街屋立面、北側拱廊、遭遇點 6 m 淨空的廣場＋10 個有碰撞的掩體、四角路燈、地面接縫、浮空的十七號門面；浮框／牆碎／裂縫撤除；遭遇點與裂口照舊。
- **圖文**：19 件正式圖文，貼在原物件的真實載體上（相片、日曆、冰箱紙條、購物清單、地圖、手記標籤、路線、明信片、信、檔案盒標籤、粉筆記號、門牌、指示牌），字高 1.6 cm 以上；全部是程式繪製，沒有外部圖。
- **測試**：EditMode 397/397、PlayMode 16/16（新增 `Case01Phase19Tests` 8、`Case01Phase19PlayModeTests` 1，含 R3 帶門走到夾層的劇情路線、廣場淨空、巡覽可視）。**batchmode，不代表臨場感通過**。
- **未完成**：住宅各房間沒有逐房重新規劃（只做第二道門／門／後廚）；核仍是暫用幾何；夾層失序門框的彩色方塊未統一；中庭偏暗、焦點偏小；部分巡覽站位約 1.5～2 m；正式 Demo 仍 Original。

---

# 2026-11-10｜Phase 1.9 整體關卡＋住宅/夾層/中庭藝術重設計（已新增正式開發規範）
使用者確認新方向：**不以還原普通英式民宅為終點，而是「符合現實建築原理的黑暗都市奇幻／遊戲化建築」**，要可探索、每房有設計感、正常住宅與失序空間共享一致藝術語彙。對 Phase 1.8 試玩回饋：門穿模/不對齊、前門入玄關不必再有第二扇內門；住宅仍略小且樣品屋感重；夾層和異域中庭有大量簡陋方塊／旋轉框與其他佔位。要求住宅一二樓、夾層和中庭整體重規劃，統一 stylized semi-realistic 3D 美術材質、視線/光影/聲音/第一人稱近看品質；**照片、文字、紙條、門牌、路牌、△○□等記號必須有正式載體、合理尺寸、世界觀一致的圖文視覺**。不只出圖或規格，要可走動的 Unity QA 與完成後再真人驗收。
**最新執行規範**：`docs/story/case01_seventeenth_door/CASE01_PHASE1_9_WORLDSPACE_ART_DIRECTION_AND_FULL_LEVEL_REDESIGN_V1_0.md`（已提交 GitHub main）。Phase1.9 是 **Case01 的設計迭代**，絕非 repo 舊 v2 分支；仍以 main 開發。先盤點並修門與多餘內門，獨立 Phase1.9 QA 完成三區設計、舊版回退、H階段/Portal/核與既有戰鬥回歸；**使用者確認前不直接覆蓋正式 Demo Original**。
**本次已提交文件與交接更新，尚未開始 Phase1.9 Unity 實作或執行其測試**；具體開發由 Claude Code 依上列完整規格實作。

---

# 2026-11-10｜Phase 1.8 沉浸式住宅與失序空間 QA：已實作（Claude；待使用者真人驗收）
結果：`docs/story/case01_seventeenth_door/CASE01_PHASE1_8_IMMERSION_QA_RESULTS.md`；對照圖 `phase1_8/`。
- **入口**：`Shepherd/Case01/Phase 1.8 沉浸式住宅與失序空間 QA`（R2，從前門內開始；預設垂直 FOV 55°、眼高 1.58 m、步速 2.2 m/s 候選）。E 開關門／調查；F1 前門、F2 原 R2↔沉浸版、F3 H0～H3、F4 聲音、F5 FOV、F6 步速、F7 眼高、F8 降低閃爍、F9 光影新／舊、F10 門正常／全開、F11 異變新／原版、F12 鏡頭微動、G 錨點痕跡原型、L 低效果。
- **內容**：v0.6／v0.7 模型依名稱就地套到 R2（舊方塊不再渲染）、逐房牆地與生活痕跡；7 扇真門（碰撞、兩面、往遠離玩家側開、不夾人、書房門只往平台開、門與錯接路由分開）；逐房光影（H3 不回暖）；程式合成的 3D 環境聲＋門的阻隔＋殘響＋腳步材質；檯燈／雜誌／水龍頭三種輕互動與第一人稱伸手；**H2 空間異變**：走廊上「通往餐廳」的門改經窄廊通往廚房，餐廳只剩從客廳進出（真的牆，只在看不到時換；H3 恢復）。
- **測試**：EditMode 389/389、PlayMode 15/15（新增 `Case01ImmersionTests` 12，含帶門的劇情路線與 H2 繞路；`Case01ImmersionPlayModeTests` 1）。**batchmode，不代表沉浸感通過**。
- **不足**：聲音是合成佔位級；Play 實際亮度與門近看要真人看；手是暫時形體；只做一個異變原型；街區十七號深度未同步；正式 Demo 仍 Original。

---

# 2026-11-10｜Phase 1.8 真人臨場感場景任務（使用者已驗收 Phase 1.7）
使用者玩過擴建 R1/R2：比較像住宅、比較不易走完；但**仍像在逛樣品房，不是真正身歷其境**。房間特色不強、探索缺光影及聲音引導；優先候選 FOV55°（垂直）/眼高1.58m，**步速未確認**，沒有明顯暈眩；使用者提出真門扇與 H 階段一二樓格局真實改變。
**下一份 Claude Code 實作規範**：`docs/story/case01_seventeenth_door/CASE01_PHASE1_8_LIVED_IN_IMMERSION_SCENE_TASK_V1_1.md`。以 R2 **獨立 QA** 實作可開關的物理門與雙向互動、逐房差異化光影與可聽見的環境音/腳步材質、v0.6/v0.7 美術素材重新對位、生活使用痕跡、第一人稱操作回饋，以及至少一個 H0→H2 的**真正可步行驗證的門路由/局部拓樸異變**。先做完整可玩的玄關→客廳→餐廳→廚房/樓梯→二樓/書房的垂直切片；不能以固定機位美照或 batchmode pass 冒充沉浸驗收。**舊 O/R1/R2、正式 Demo、戰鬥/核校正邏輯保持不變**。夾層偏錨點/空間校正、異常中庭偏未來第一人稱即時戰鬥（未實作，不在本輪範圍）。本次只提交規格與交接，並未修改 Unity 原始碼或執行 Unity 測試。

---

# 2026-11-10｜Phase 1.7 住宅尺度與探索重構：已實作（Claude；待使用者真人試玩 O／R1／R2）
結果與量測：`docs/story/case01_seventeenth_door/CASE01_PHASE1_7_REDESIGN_RESULTS.md`；平面圖與量測表：`phase1_7/`。
- **Phase 1.5 P0 先修（a09c45a）**：滑鼠鎖定每影格與實際狀態對齊、只有真的鎖住才轉視角（根因：屋內 OnDestroy 晚一影格放開游標、失焦）；路牌改兩行並依文字實際尺寸縮進牌面（門牌、名冊、計程車牌一起）；失序門虛空背板貼到牆的另一面並加寬（斜角不再漏街燈）。真人仍需在 Game View／Standalone 驗收。
- **R1／R2**（`Case01HouseBuilder.R17.cs`，完整房屋生成方案）：面寬 10 m、前門 x7.1（與街區立面一致）、縱深 18 m（主屋兩層 12 m＋後段單層廚房 6 m）；12 m 側廊、走廊盡頭轉身上樓、客廳／餐廳迴圈、二樓沿樓梯井走廊到後段書房、前段第三扇門。R2 加前廊、錯位門洞、門框深度、走廊收束低樑、二樓偏置拱門分段。主路線 O 48.8 m → R1 67.7 m → R2 71.5 m。所有劇情 ID、H0～H3、錯接、第三扇門、夾層、戰鬥、核校正 v0.3、FP-001、前門保留。4 個 QA 專用環境觀察點（不進日誌、可移除）。
- **QA**：選單 `Shepherd/Case01/Phase 1.7 住宅尺度與探索重構 QA`：F1 回玄關（重新計時）、F2／F3 固定視點、F4 平面圖、F5 FOV 55～70、F6 步速 1.8／2.2／2.6／3.5、F7 眼高 1.58／1.65／1.72、F8 降低閃爍、F9 O→R1→R2、F10 滑鼠靈敏度、F11 H0～H3、F12 加減速；面板記錄這一趟走到各房間的秒數。截圖／量測：`Shepherd/Case01/Phase 1.7 截圖與尺度量測`。Phase 1.6 QA 保留。
- **測試**：EditMode 377/377、PlayMode 14/14（R1、R2 各以真實移動跑完整流程到前門）。**batchmode 腳本測試，不是真人試玩**。
- **未完成**：正式 Demo 預設仍 Original；街區十七號本體深度仍 10 m（採用前要加深）；R1／R2 是 v0.5 程序家具（未套 v0.6／v0.7 美術）；燈光引導未做；5～8 分鐘探索時長沒有真人計時。

---

# 2026-11-10｜Phase 1.7 住宅尺度＋第一人稱探索正式重設計（使用者真人試玩後授權）
使用者已玩 Phase 1.6 A/B/C，反饋仍「不像真的第一人稱走進房子、空間太小、沒幾步就走完、尚無足夠探索」。**更新決策：正式放寬 10×10m 住宅外框與只做錯位門洞的限制，允許重新設計住宅空間、連接/走廊、玩家室內移動、鏡頭與探索流程**，以「讓玩家感覺真，而非 1:1 還原真實」為優先。**正式重設計規範**：`docs/story/case01_seventeenth_door/CASE01_PHASE1_7_PLAYER_SCALE_AND_FULL_LAYOUT_REDESIGN_V1_0.md`。
已讀 main：Phase 1.6 A/B/C 仍同 10×10m，C2 擴尺度未做；玩家 WalkSpeed 3.5m/s、RunSpeed 6.5m/s；約 5m 直線正常步行 1.43 秒，可能造成走幾步就到頭的感受。Phase 1.5 P0 游標轉向／路牌／第三扇門仍待完成（依最新 Phase 1.6 交接），**應先修或確認已修，再進入新的真人尺度 QA**。新要求做真正擴尺度的 R1（長形排屋）與 R2（空間節奏＋探索）及可切換步速/FOV/眼高、前 5–8 分鐘可探索切片，保留 Phase 1.6 舊 QA 作基準；同時保護所有戰鬥/謎題/H 階段與正式 Demo。使用者已授權**開始重構**，不用再詢問是否容許擴建；但未經真人選定前，不直接覆蓋正式 Demo 預設，需確保可回退。
**本輪 GitHub 操作僅新增 Phase 1.7 規範與更新交接，尚未重寫 Unity 程式或執行 Unity 測試；交由 Claude Code 依規範實作並提交 main。**

---

# 2026-11-10｜Phase 1.6 空間結構灰盒 QA：已實作（Claude；待使用者盲測選定 A／B／C）
依 `CASE01_PHASE1_6_LEVEL_LAYOUT_AND_SPATIAL_RHYTHM_QA_V0_9.md`。結果、現況診斷、連接處差異表、尺寸、問卷、建議與 C2 成本：`docs/story/case01_seventeenth_door/CASE01_PHASE1_6_SPATIAL_QA_RESULTS.md`；平面圖與視線量測表：`phase1_6/`。
- **前置**：Phase 1.5（滑鼠相對轉向／游標、路牌破框、第三扇門漏街燈）**尚未實作**；Phase 1.6 依使用者指示先做，只新增獨立 QA 檔案，沒有碰玩家操作、游標、路牌、Portal。
- **不變**：正式 Demo、Original 預設、v0.5 A、其他 QA、戰鬥、謎題、H0～H3、失序門、異常空間；`Case01HouseQA` 只加空的 `LayoutPostBuild` 掛勾。沒有整棟放大或縮小玩家。
- **方案**（同 10×10 m 外框）：A＝v0.5 A 原樣；B＝錯位／收窄開口、門框深度、冰箱移到廚房門邊、樓梯牆垛（不改分區）；C1＝前廊、客廳門移到內玄關、半遮開放層架、較密的廚房、樓梯低樑、二樓平台到臥室的短走廊。C2（+10／20％）未做，成本見結果文件。
- **QA**：選單 `Shepherd/Case01/Phase 1.6 空間結構灰盒 QA`：F1 回玄關、F2／F3 固定視點（13 個）、F4 平面圖（大地圖顯示目前看得到的地面）、F5 FOV 70／60、F6 H0～H3、F7 灰盒／原材質、F8 降低閃爍、F9 方案 A→B→C、F10 盲測。截圖與量測：`Shepherd/Case01/Phase 1.6 灰盒截圖與視線量測`。
- **量測重點**：客廳入口看餐廳 A 59％（看得到餐桌）、B 14％（看不到）、C 59％；前門內 C 看不到任何房間；B／C 進廚房先看到備餐檯、轉身才看到冰箱紙條；B 玄關到餐廳多走約 2.7 m；B／C 的牆垛讓樓梯較晚出現（要真人確認找不找得到）。
- **測試**：EditMode 357/357、PlayMode 13/13（新增 `Case01SpatialQaTests` 18、`Case01SpatialPlayModeTests` 1；A／B／C 各自以真實移動走完一樓→二樓→錯接→第三扇門）。**batchmode 腳本測試，沒有真人鍵鼠試玩。** commit a035408（程式）＋文件 commit。
- **下一步**：使用者盲測後選定 A／B／C 或混合版，再另開正式住宅重構任務；未選定前不套入正式 Demo。

---

# 2026-11-10｜Phase 1.6 關卡空間結構與探索節奏灰盒 QA（新增待執行）
使用者觀看遊戲關卡比例與灰盒設計短片後指出：CASE01 住宅太多四方形房間、房間連接處缺乏差異、一次可看完太多空間，僅靠增加家具與貼圖無法根治。**新規範**：`docs/story/case01_seventeenth_door/CASE01_PHASE1_6_LEVEL_LAYOUT_AND_SPATIAL_RHYTHM_QA_V0_9.md`。Phase 1.6 接續 Phase 1.5（不取代）；先保障滑鼠、路牌、失序門等 P0，並確認 Phase 1.5 實作狀態，再建立獨立可自由行走的 A 原版、B 錯位門洞/視線遮蔽、C 過渡空間/空間節奏灰盒 QA。**正式 Demo、Original 預設、現有 V05A、戰鬥、謎題及 H 階段保持不變**；不直接整棟放大 20–30%，玩家試玩後才決定正式方案。本次只建立規格與交接，**沒有執行 Unity 修改或測試**。

---

# 2026-11-10｜Phase 1.5 真人視角與沉浸式空間 QA（最新待執行）
使用者已親自遊玩 Phase 1 v0.7，反饋：住宅各非客廳空間仍空曠，10×10m 房屋一次可看太多、缺探索感；街區與事務所仍顯簡陋、街區無生活痕跡；多數房間過亮且明暗均勻，H0 生活假象應逐漸揭露 H2/H3 荒廢冷清且 H3 不回暖；第三扇門斜角仍偶見街燈；**街道路牌文字超出板面**；**滑鼠轉頭碰到螢幕邊緣就轉不動**（優先排查 Cursor Lock、focus、輸入來源而非只調敏感度）。
正式 Claude Code 任務：`docs/story/case01_seventeenth_door/CASE01_PHASE1_5_IMMERSIVE_EXPLORATION_QA_V0_8.md`。先修滑鼠/路牌/門透視的 P0；再做獨立、可自由走動的 55°/60°/65°/70° FOV、視線遮蔽／房間生活密度、H0/H2/H3 光線引導、街區/事務所小範圍可信度 A/B QA；**不立即擴建正式房屋、不改 Demo Original 預設、不改遊戲規則/UI**。先從真人視角/空間感驗證後再決定屋內尺度與完整美術方向。**本次僅上傳規格文檔及更新交接，未修改 Unity 程式或執行 Unity 測試，未由此啟動 Claude。**

---

# 2026-11-10｜Demo Phase 1（v0.7）場景品質統一與視覺錯誤修復：已實作（Claude；待真人驗收）
依 `CASE01_DEMO_PHASE1_VISUAL_CONSISTENCY_AND_QA_TASK_V0_7.md`。缺陷清單與處理紀錄：`docs/story/case01_seventeenth_door/CASE01_DEMO_PHASE1_BUGLIST_V0_7.md`。**格局預設、Flow／Portal 路由、核校正規則、戰鬥數值、卡牌、戰鬥 UI、探索 HUD 都沒有改；失序門外觀維持 v0.5（最終流體特效另案）。**
- **P0（commit 786299d、7938f43、7c0fece）**：拿掉街區十七號二樓的門形痕跡；所有失序門加「門後虛空」單面背板（第三扇門不再透出屋外街景）；夾層／中庭／失序體放渲染層 30、街景放 29，探索相機依所在房間裁切；方案 A 玄關→廚房的門封成實牆（動線＝玄關→客廳→餐廳→廚房／樓梯）；Demo 屋內只由 `Case01HouseQA` 讀輸入（導演不再同時讀）。完整 Demo 閉環有 EditMode 與 PlayMode 真場景測試。
- **P1 住宅（d7c98c8）**：`tools/blender/case01_house/`（第二個 Blender 模組，沿用 v0.6 建模工具與繪畫感貼圖；29 FBX＋19 PNG）＋ `Case01ArtKit`（共用材質、換皮）＋ `Case01HouseArt`：方案 A 玄關、廚房、餐廳、書房、臥室、平台拉到客廳 v0.6 等級。只在 Demo（方案 A）、客廳美術 QA 與品質回歸 QA 套用。
- **P1 事務所／街區（09fdba0）**：`Case01AreaArt`（兩種格局都套用）：事務所家具與牆地天花；街區石板人行道、柏油、磚、雙坡石板瓦屋頂、立面模組、維多利亞式鑄鐵路燈、前院欄杆；16／18 號前院的隱形牆補上看得到的矮牆；十七號只有一樓立面細節。方案 A 屋內窗外看到同一套外景。
- **QA**：選單 `Shepherd/Case01/Demo Phase 1 品質回歸 QA`（從街上看 17 號開始）：F1 事務所、F2 街區看 17 號、F3 進 17 號、F4 下一個視點（屋內 12 個：玄關、客廳、餐廳、廚房、廚房側樓梯、平台／儲藏室門、書房、臥室、第三扇門正面／斜角、夾層、中庭形成；屋外：事務所 3 個、街區 4 個）、F6 屋內 H0→H3、F7 新／舊美術（跨區域保留）。截圖：`Case01V05Capture` 的 `phase1`（新舊對照）、`p0`（`-captureTag before/after`）、`living`。
- **測試**：EditMode 339/339、PlayMode 12/12（新增 `Case01Phase1P0Tests`、`Case01DemoChainTests`、`Case01Phase1QaTests`、`Case01HouseArtTests`、`Case01AreaArtTests`、`Case01DemoPlayModeTests`）。**全部是 batchmode 腳本測試與截圖，沒有真人鍵鼠試玩。**
- **未完成／待驗收**：Demo 正式預設格局仍是 Original（方案 A 的美術只在選方案 A 時出現；是否改預設待使用者決定）；事務所書櫃與會客沙發只換材質、外形仍是方塊；街區樹木仍是球體；夾層牆面紫紋與失序門最終特效未動；燈光沒有精修；7c0fece 的 commit 訊息中文亂碼（未改寫歷史，內容以本段為準）。

---

# 2026-11-09｜Demo Phase 1 場景品質統一／穿模與遮擋回歸（任務）
使用者已玩過 v0.6 客廳；目前客廳已有初步品質但離最高參考圖仍有差距。**最新開發決策**：先讓其餘住宅房間、事務所及街區拉齊至「現有客廳 v0.6」的初步模型品質，並優先修明顯穿模、異常 Portal 由屋外可見／穿出二樓外牆、玄關↔廚房應封閉、場景切換/互動／碰撞問題；之後再做 Phase 2 戰鬥 UI、Phase 3 音樂/探索 HUD、Phase 4 全域高階美術。正式 Claude 開發任務：`docs/story/case01_seventeenth_door/CASE01_DEMO_PHASE1_VISUAL_CONSISTENCY_AND_QA_TASK_V0_7.md`。先查最新版是否已修，不重複建造已完成的事務所/街道/客廳。**本次僅新增任務文檔與更新交接，沒有改 Unity 程式、素材或跑測試；Claude Code 尚未由此直接啟動。** 要求獨立 QA、P0 優先、每小批驗證提交 main，保護使用者原本保留的本機未提交變更。

---

# 2026-11-09｜Case01 客廳美術標準間 v0.6：第一版已實作（Claude；待真人驗收）
依 `CASE01_LIVING_ROOM_ART_STANDARD_IMPLEMENTATION_V0_6.md` 與使用者提供的兩張概念圖（只作美術參考）。**只升級 v0.5 方案 A 的客廳 H0 標準間，只在新的獨立 QA 中出現；住宅一般 QA、住宅 A/B QA、Demo、事務所、街區、戰鬥、失序門、核校正都沒有套用或改動。**
- **建模方式**：本機 Blender 5.2（背景模式、Python／bmesh 程序建模；沒有用 Blender MCP，也沒有外部模型／貼圖素材）。腳本 `tools/blender/case01_living_room/`（`build.py` 重建全部、`models.py` 19 個模型、`textures.py` 23 張繪畫感貼圖、`preview.py` Workbench 預覽）。輸出 `unity/Assets/Exploration/Case01Art/LivingRoom/Resources/Case01LivingRoom/`（FBX＋PNG＋.meta，約 3.5 MB）。重建：`blender -b --factory-startup --python tools/blender/case01_living_room/build.py`。
- **模型**：雙人沙發（捲邊扶手、分件座墊／靠墊鼓起與下陷、車削小腳、搭在扶手上的格紋毯）、扶手椅、抱枕、茶几（圓角桌面、桌裙抽屜＋黃銅把手、車削腳、下層板）、側桌、客廳書櫃（側板／企口背板／上方線腳／踢腳／四層層板，書由 Unity 依原版相同亂數擺在層板上）、書（圓角書背＋書頁塊、7 色書背圖集）、英式上下拉窗（外框、上下兩扇、會合橫檔、直櫺、室內窗套、窗台與裙板；保留原本透明玻璃與窗外街景）、厚重落地窗簾（鐵桿＋尾飾、褶、束帶）、陶瓷黃銅桌燈＋鼓形燈罩、地毯（花心＋雙邊框＋流蘇）、維多利亞式壁爐架＋鑄鐵爐框＋爐柵炭火＋磁磚爐床、電視與矮櫃、相框／畫框、盆栽（葉卡）、壁爐鐘／燭台／花瓶／茶杯、天花板線板。牆面貼壁紙（依現有牆段自動逐段貼、門窗洞留空）、長條木地板、天花灰泥。
- **整合**：方案 A 客廳原家具改放在 `LivingOld` 群組（調查熱區移回一樓群組，不受切換影響）；`Case01LivingArt` 在同一錨點擺新家具、依外形加碰撞、合照第二人與牆上相框 H1 空白透過 `PhotoSecondFigureAlt`／`LivingFramePhotoAlt/BlankAlt` 與原版同步、H1 缺書加入同一份清單；桌燈交給 `Case01Mood`（H1～H3 失溫、H3 不回暖），爐火與燈罩自發光只在 H0。
- **QA**：選單 `Shepherd/Case01/客廳美術標準間 QA（v0.6）`（啟動鍵 "living"）：直接站在客廳入口；F7 新／舊美術切換（同一位置）；F6 H0→H2→H3（玩家位置與視角不變）；F1 回客廳入口；F8 降低閃爍；可自由走動檢查尺度與碰撞。截圖：`Case01V05Capture` 的 "living" 組（新舊同角度、H2／H3、近景）。
- **測試**：EditMode 317/317（新增 `Case01LivingArtTests` 7 個：模型確實載入且非 Primitive、無洋紅 shader、新舊切換只換顯示與碰撞、合照／朋友卡片／夾便箋的書兩版都可調查並走到餐廳、H0／H2／H3、門洞淨空、F1 不殘留、其他 QA 不套用）；PlayMode 11/11（新增 1 個：實際 Play 啟動、走到壁爐前對準合照、F7／F6、走到餐廳）。**全部是 batchmode 腳本測試，沒有真人鍵鼠試玩。**
- **未完成／待驗收**：真人判斷風格是否達到「正式產品」與概念圖方向；牆面整體偏暗、壁紙花紋很淡；窗簾與格紋毯仍是程序布片，沒有布料模擬；沒有雨景與窗玻璃雨痕；家具沒有法線貼圖或 AO 烘焙（只有繪畫感底色）；餐廳／廚房／玄關／二樓尚未套用；是否成為正式預設由使用者決定。

---

# 2026-11-09｜Case01 客廳美術標準間 v0.6：完成規格與可行性評估
使用者已選定一組風格化半寫實的英倫住宅概念圖方向與 ChatGPT 一樓概念板，但**生成圖片只是美術參考，不能當有真實座標的 Unity 施工圖**。新施工規格：`docs/story/case01_seventeenth_door/CASE01_LIVING_ROOM_ART_STANDARD_IMPLEMENTATION_V0_6.md`，已讀現行 main 住宅 `Case01HouseBuilder.cs`、`Case01HouseDecor.cs`、`Case01HouseQA.cs`、`Case01ArtSet.cs`。目前 v0.5 A/B 布局、透明窗與窗外場景、H0–H3、Hotspot 已存在；建議只做 v0.5 A **客廳獨立美術 QA**，優先沙發、茶几、書架／合照、窗、燈具；不改格局、不強制加壁爐、不換 URP/HDRP、不覆蓋街區/事務所新成果；先實測客廳空間與保留線索，再做 old/new + H0/H2/H3 對照。可用 Blender 建模，但 Blender MCP 非必要。**本次實際僅新增規格文件與更新交接，未修改 Unity、美術模型、場景或執行測試，也未直接指派 Claude Code。** 使用者確認後再由 Claude 實裝並提交。概念圖在聊天附件，未加入 repo，需另提供給 Claude 或以文件文字規格起步。

---

# 2026-11-09｜Case01 v0.5 真人試玩：住宅可信度＋失序體/Portal 修正＋事務所街區開工（本段最新）
**本次僅提交文件，沒有修改 Unity C#、Scene、shader、模型或執行 Unity 測試；Claude 尚未由本次工具呼叫啟動。** 新任務：`docs/story/case01_seventeenth_door/CASE01_RESIDENTIAL_ART_DIRECTION_AND_DEMO_INTEGRATION_V0_5.md`，依使用者 v0.4 真人試玩回饋，**優先於舊 v0.4 格局與 Portal 視覺設計中衝突的要求**。
重點：①一樓原 v0.4 B 反向樓梯位於玄關、與前門牆之間留畸零空間；玩家原意是樓梯靠餐廳／廚房一側。需獨立 QA 設計 A/B 格局，先有生活邏輯、再擺家具，客廳／餐廳／廚房／玄關可不同面積；不要直接覆蓋已可玩布局。②廚房取消孤立單椅圓桌、改有水槽爐具櫥櫃的備餐區；客廳具沙發/電視/書架，母女合照從餐桌正前方移至客廳生活位置；餐廳主角是二→一餐具；玄關有鞋櫃、掛衣與牆畫。③二樓書房書架必須真有層板和內嵌書本，不是方塊外貼；艾琳房間有生活個性；儲藏室仍鎖閉但移除「QA 未開放」的劇外文案。④窗戶由實心藍色板改透明、窗外有可見背景。⑤失序體形成前黑佔位模型先閃現、進戰鬥又變回舊黑模型，需修可見性時序與探索/戰鬥外觀一致，不改戰鬥規則。⑥失序門不只灰框+動態膜，須彩色 RGB 電視故障、流動/破損邊緣與安全降低閃爍，獨立 Portal QA。⑦**立即並行開始事務所＋16/17/18 號街區可玩場景**，最小 Demo 閉環 Office→Street→House→Street→Office，跨 Scene 保留委託/修核/FP-001。
**保留**：v0.4 自語/殘響、H3 冷清、核 v0.3、戰鬥數值、原有 QA；本輪 UI 全域重設仍另開。Claude 分 Phase 0 盤點與平面圖、Phase 1 住宅、Phase 2 失序體、Phase 3 Portal、Phase 4 事務所街區（Phase 4 可與前面平行），各自測試、commit main，回報真人待驗收。

---

# 2026-11-09｜Case01 v0.4 最新真人試玩：空間敘事／格局／H3 氛圍（本段最新）
新增可直接交 Claude Code 的詳細實作規格：`docs/story/case01_seventeenth_door/CASE01_SPATIAL_NARRATIVE_PASS_CLAUDE_TASK_V0_4.md`，優先於舊 v0.3 美術、核修復與 v0.5 關卡文檔中衝突的部分。**本輪僅 docs，同步任務與舊規格優先級；未修改 Unity 程式／素材、未執行測試、未啟動 Claude Code。**
**使用者真人新回饋**：空間錯接後加主角自語（例如「書房門怎會通到餐廳？」）、第一章住宅默認不使用同伴常駐解題提示；在玄關／餐廳／女兒臥室或書房／樓梯平台加入母女生活的虛影與聲音殘響（內容不可提前證明艾琳結局）；失序 Portal 由純紫色光框／紫色膜變成 CRT 故障邊框＋雪花噪點，不改 portal route；H1 開始全屋漸暗漸冷、H2 更冷清灰塵舊化、**H3 修核後空間可恢復正常但房屋仍冷清、破舊、不回 H0 溫馨暖光**；一樓四方互通太直白，提出封閉玄關↔餐廳直接開口、真正反轉上樓方向，**要獨立格局 A/B QA、先驗收後才變一般正式布局**；核校正 v0.3 保留已實作玩法，只補低提示密度的自語與玩家理解術式的視覺導引；現行 Combat Demo UI 雖已新版仍被認為尖銳／粗糙／缺乏美術辨識度，**整套 UI 美術重設另立獨立輪次，本輪不做**。
**已有實作背景（不是本輪新成果）**：前一輪 `main` 已有 Case01Art 的 Built-in 材質與燈光、失序體凝聚演出、核校正 v0.3 獨立模式、Combat Demo HUD／Tutorial／Fx；按下方已完成段核對當前程式，別以過時初版灰盒覆蓋。Claude 本輪執行建議：A 自語字幕 → B H0–H3 與 glitch 門 → C 記憶殘響 → D 一樓封門／反向樓梯可切換 QA；每階段測試與提交 `main`，要保留原 CombatLab3D、AnomalyStreetDemo、戰鬥核心與 FP-001。

---

# 2026-11-09｜Case01 v0.4 空間敘事 實作進度（Claude）
**Stage A｜主角自語（已實作、已測）**：Case01 第一章不再使用同伴通訊解題（`Case01Response.Radio` 與 `Case01Hud.ShowRadio()` 架構保留給其他案件，Case01 不再呼叫）。新增 `Case01Say`（事件 ID）與 `Case01Texts.SayLine()`（規格台詞庫 17 句，含 3 句自行補寫的小句：樓梯異常、反制、v0.3 錨點的「我固定的是可靠的連接，不是記號本身」），由 `Case01Flow` 在因果狀態**首次**成立時加入回應（`Case01Response.Monologue`，依 ID 去重；重要句記入日誌「自語」）。觸發：S00 啟動進門、餐具改寫首次回餐廳、H1 首次離開餐廳、書房線索齊全、樓梯錯接後進平台（H2＋第三扇門）、第一次／第二次錯接到餐廳、首次進夾層、反制、戰後第一次碰核、核前缺證據、v0.3 預演錯誤／正確錨點／第二關係／穿門寫回、核穩定後首次回一樓。`Case01Hud` 新增低位自語字幕隊列（標示〔主角・自語〕、2.5～5 秒依字數、淡入淡出、最多排 3 句、Tab 略過），在調查面板、選項、日誌、短觀察、檢視、轉場、演出時暫停，進入戰鬥／跳轉／結束時清除；F1～F5 跳轉不重播。v0.2 不套用 v0.3 的教學句。
**QA**：新選單 `Shepherd/Case01/空間敘事 v0.4 QA`（`Case01QaMode.NarrativeV04`）：F6 H0～H3、F7 逐句預覽自語（不改流程）。
**測試（Stage A）**：EditMode 256/256（新增 `Case01MonologueTests` 6 項；改寫 `Case01FlowTests` 與 `Case01HouseQATests` 中原本檢查同伴通訊的斷言）、PlayMode 8/8（真實 Play 下自語顯示時照常移動調查、面板開啟時不疊字）。未經真人試玩。
**Stage B｜H0→H3 衰退、H3 不回暖、失序門訊號故障（已實作、已測）**：新檔 `Case01Mood.cs`（純計算：各房主燈、小燈、燈泡／燈罩自發光、三色環境光、窗邊冷光、舊化程度）。H1＝全屋開始變冷（餐廳／客廳先、亮度降）；H2＝普遍冷清（主燈冷灰 70%、小燈失效或只剩一半、窗邊冷光增強）；**H3＝冷白／中性偏冷、亮度 72%、小燈 30%、燈泡與燈罩不再透暖光；核、夾層燈、斷裂術式線、門框歸位光改為冷白**（原 v0.3 所有回暖處都已改）。`Case01HouseQA.UpdateLights` 改為依階段目標約 1.5 秒漸變（重建／跳轉直接到位），餐廳緩慢起伏與樓梯平台不安閃動保留且受降低閃爍控制，H3 停止。新檔 `Case01Aging.cs`：每房牆角積塵、牆面污痕、小塊剝落、地上紙張（無碰撞體、柔邊程序遮罩、避開門窗樓梯井與熱區），H1 只在餐廳／客廳、H2 全屋、H3 保留灰塵污痕但紙張收走；與 v0.2 異變一樣只在玩家不在該房間時切換。新 shader `Case01Art/Resources/Case01PortalGlitch.shader`（Built-in、程序雜訊：電視雪花、掃描線、間歇橫向撕裂、緩慢亮帶、去飽和黑灰冷白＋撕裂處少量紫）＋ `Case01Glitch.cs`：每扇通路門自己的膜材質，依路由狀態分五級（未啟動／未定／錯接／已錨定／已校正：校正後雪花與撕裂停止，只剩極淡掃描線），第三扇門、17 號門、中庭裂口的門框改成黑灰＋斷續冷白光與輕微橫向跳動（取代紫色發光框）；錯接／未定的門有輕微電流雜音（`portalVolume` 可調、戰鬥中靜音、失焦暫停）。降低閃爍：噪點變慢、撕裂減少、門框不跳。**外觀與 `Crossed()`／路由完全解耦**（膜無碰撞體；不關閉任何通路）。
**QA（Stage B）**：空間敘事 v0.4 QA 新增 F9 失序門預覽（錯接書房門 → 夾層未定 → △ 錯接 → △ 已錨定 → 校正後）；F6 H0～H3。截圖：選單 `Shepherd/Case01/空間敘事 v0.4 截圖` 或 `-executeMethod Shepherd.Exploration.Editor.Case01NarrativeCapture.CaptureFromCommandLine`（同視角 H0～H3 的客廳／餐廳／書房、五種門）。
**測試（Stage B）**：EditMode 263/263（新增 `Case01MoodGlitchTests` 7 項：規則 H3 不回暖且不回 H0、實際場景 H3 主燈／小燈／燈泡／核／夾層／環境光皆不回暖且離開還原、階段漸變不硬切、舊化各階段與不當面切換與無碰撞、門狀態對應與 shader／降低閃爍／校正後停止與雜音、故障膜下照常穿門、F9 預覽）、PlayMode 8/8。未經真人試玩（光色是否過暗、噪點強度與雜音聲量都需實測）。
**Stage C｜記憶殘響（已實作、已測）**：`Case01Echoes`（四段）＋ `Case01Texts.EchoLines()`（規格候選對白；說話者標為「殘響・年長的聲音／年輕的聲音／遠處的聲音」，**不寫成母親、女兒或任何人的實況**）＋ `Case01EchoPlayer.cs`（場景演出）。觸發（每段每次流程一次，依事件、不依每幀座標）：玄關＝QA 從 S00 啟動時（在進門自語之前）；餐廳＝餐具改寫前第一次進餐廳；書房＝H1／H2 第一次進書房；樓梯平台＝H2 之後再次回到平台（只有遠處的聲音＋主角一句「……是剛才的聲音？」，不在剛錯接的那一刻搶戲）。演出：半透明殘像剪影（膠囊＋頭、最高 30% 透明度、無高光、無碰撞體、可降低動態），只在自己的字幕播放時淡入、結束淡出後移除；字幕走同一個低位隊列（殘響正體、自語斜體）；**不鎖鏡頭與移動**，玩家離開該房間或走遠 7 m、按 Tab、進入戰鬥、跳轉、結束時立即結束並停聲；台詞記入日誌「記憶殘響：○○」並註明「殘響是異域留下的痕跡，不能當成實況的證明」，略過也不會錯過線索。聲音是程式產生的**占位低語**（聽不出字，獨立音量 `echoVolume`），尚無角色配音，未使用任何合成人聲。
**QA（Stage C）**：空間敘事 v0.4 QA 新增 F10 逐段回放殘響（在對應階段與位置，不需重新破關、不改流程去重）。截圖工具同時產生 `echo0～3`。
**測試（Stage C）**：EditMode 269/269（新增 `Case01EchoTests` 6 項：台詞簡短含蓄並記入日誌、四段只在對的階段觸發一次且重覆進房不刷、剪影半透明無碰撞並與字幕同步後移除、走開／Tab／戰鬥／跳轉都結束並停聲、殘響中照常調查、F10 回放）；PlayMode 9/9（新增：真實 Play 下走開即略過殘響、故障門照常穿過、離開場景所有門雜音與低語停止；原餐廳測試加上玄關殘響被走開略過、進餐廳出現餐廳殘響）。未經真人試玩（殘像的存在感、低語是否干擾、片段節奏都需實測）。
**Stage D｜一樓格局 A/B 與真反向樓梯（已實作、已測；正式 QA 仍是原版）**：`Case01Floorplan { Original, V04 }`，`Case01HouseBuilder.Build(..., floorplan)`；**未指定時一律 Original，現有室內 QA、美術 QA、核校正 v0.3 QA、空間敘事 QA 都不受影響**。格局 B：①玄關↔餐廳的開口（z=5、x=6.5）改成有碰撞的牆，餐廳改由客廳進出（玄關→廚房→客廳→餐廳，每房仍有合法路線）；②**樓梯真的反向**：同一個樓梯井（x8.8～10），北端 z4.0 起步、往南上到 z1.0，頂端落在原本南側的樓板上、就在第三扇門旁；梯段由 3.6 m 縮短為 3.0 m（約 45°，角色爬坡上限 50°），北端留 1 m 起步空間（從玄關沿東側走到東北角再轉身上樓＝半轉角）；樓板開口改為 z1.0～4.0、樓梯井欄杆改在北緣、樓梯高端下方封住。房間範圍、通路、到達點、熱區、燈光、相機與 F1～F6 都沿用（沒有擴建或加房間）。錯接（書房門→餐廳）照舊，傳送後可經客廳、廚房回到樓梯（不會被封住）。提示文字依格局改寫。
**QA（Stage D）**：新選單 `Shepherd/Case01/一樓反向樓梯 v0.4 QA`（格局 B；**F9 切換 A/B**，F1～F4、F5 保留目前格局）。截圖與路線實測：選單 `Shepherd/Case01/一樓格局 A／B 截圖與路線實測` 或 `-executeMethod Shepherd.Exploration.Editor.Case01FloorplanCapture.CaptureFromCommandLine`（一樓／二樓俯視、玄關往樓梯、玄關北牆、樓梯底／頂第一人稱，並寫出 `floorplan_routes.md`）。
**路線實測（同一控制器步行、真實碰撞、固定路點；不是最短路徑估算）**：玄關起點→餐桌旁 A 4.4 m／1.3 s，B 12.4 m／3.5 s；玄關起點→二樓書房門前 A 9.0 m／2.3 s，B 14.4 m／3.8 s；錯接到餐廳後→回二樓書房門前 A 12.9 m／3.7 s，B 26.5 m／7.2 s；平台→第三扇門前 A、B 皆 3.2 m／0.9 s。**B 的回訪負擔（尤其錯接後回二樓）約為 A 的兩倍，需真人判斷方向感與探索感是否值得。**
**測試（Stage D）**：EditMode 275/275（新增 `Case01FloorplanV04Tests` 6 項：原版不變且為預設、B 的封牆／相通開口／反向樓梯坡度與起步與到達空間／樓板開口／房間通路熱區、真實移動上下反向樓梯與錯接後回得來、**格局 B 完整流程：玄關→餐具（經客廳）→反向樓梯→書房→錯接餐廳→回二樓覆寫→夾層→既有戰鬥→v0.3 關係校正（穿 17 號門寫回）→回夾層拿 FP-001 並檢視→前門出口，13 個旗標全部成立**、格局 B 的 v0.2 三段修復路線、F9／F1～F4／F5 保留格局）；PlayMode 10/10（新增：真實 Play 下玄關直走餐廳被擋、爬上反向樓梯到平台、F9 切回原版）。
**尚未完成／待真人驗收（v0.4 全部）**：所有結果皆為 batchmode＋腳本輸入，**未經真人鍵鼠試玩**（自語字數與時機、H2／H3 是否過暗、故障門噪點與雜音、殘響存在感、格局 B 的方向感與回訪負擔）。格局 B 尚未取代正式格局，待使用者驗收後再決定。殘響沒有角色配音（占位低語）；舊化痕跡是簡單薄片；夾層牆面本身的紫色紋路未改（本輪只改失序門）；核校正 v0.3 的引導只加了主角自語與門的狀態外觀，裝置文字本身未重寫。

---

# 2026-11-08｜Case01 公開 Demo 戰鬥 UI 與首戰教學 實作進度
依 `CASE01_COMBAT_DEMO_UI_TUTORIAL_CLAUDE_TASK_V0_3.md`。**BattleController、RoundResolver、規則、數值、卡牌、敵人數量／AI、勝負條件都未修改。**
**第一步：Demo 戰鬥 HUD＋獨立 QA（已實作、已測）**：新檔 `unity/Assets/Battle/UI/Arena/Demo/`（`CombatDemoHud.cs` 覆蓋式 view、`CombatDemoTheme.cs` 色票／尺寸、`CombatDemoText.cs` 集中文案）。它掛在既有 `CombatArenaView` 上，只讀 `CombatLabSession` 快照與 Core 預估、`CombatArenaView` 的播放狀態，所有操作轉發給同一個 Session 與既有按鈕邏輯（確認／略過、調度、重置），**不建立第二套戰鬥或公式**。舊 HUD 面板隱藏但物件保留（結果橫幅、浮字、畫面閃光照用；舊的公開存取與測試照舊）；CombatLab3D、AnomalyStreetDemo 不掛新 HUD。版面（參考 1600×900）：左上 錨定值（生命）條＋預估、擬態錨定（先吸收傷害）、敵方回合預估威脅；上方中央 AP 三顆菱形＋「每張 1 AP」；右上 三學派分頁（名稱＋方向描述，確認時鎖定）＋戰鬥紀錄（展開）；敵人頭上名牌（失序值條與回合後預估、下回合攻擊、預計影響、連結／校正／束縛）；下方左 七張手牌（元素色＋符號 ▲■◆、1 AP、目前學派的效果名與數值、功能；已排入的抬起並標「第 N 張」；懸停顯示詳情）；下方右 術式編排三槽（順序、效果、預估結果、目標「目標：甲 ⇄」可更換）、槽間承接標記、三連共鳴進度（「再一張…即成三連」／成立）、預估（你將得到→目標將受到→敵方回合→回合後，皆標「預估」）、主按鈕確認施放／略過動畫、次要調度與清空。正式 Case01 路徑不顯示「重置戰鬥」。Case01 房屋 QA 的戰鬥（`Case01HouseQA.StartEncounter`）已改用新 HUD。
**QA 入口**：選單 `Shepherd/Case01/戰鬥 Demo UI QA`（場景 `Assets/Exploration/Scenes/Case01CombatDemoQA.unity`：只有 Case01 首戰兩敵）；F1 重來、F9 重置戰鬥、F10 切換舊版 HUD 對照、T 教學開／關（第二步生效）。截圖：選單 `Shepherd/Case01/戰鬥 Demo UI 截圖` 或 `-executeMethod Shepherd.Exploration.Editor.Case01CombatDemoCapture.CaptureFromCommandLine`。
**測試（第一步）**：EditMode 237/237（新增 `Case01CombatDemoHudTests` 10 項：舊面板隱藏／QA 工具、牌面與學派切換取自規則、各學派預估取自 Core、加入／移除／清空、AP 上限被 Core 拒絕、承接與共鳴、目標選擇與更換保持順序、調度走既有邏輯、確認後第二次按是略過不重複提交、空序列結束回合、目標解除後名牌停用、勝負橫幅、面板不重疊不出界不遮中央、字級 ≥16、QA 重來／重置／舊版對照、Case01 戰鬥使用新 HUD 且勝利回到探索）；PlayMode 7/7（新增實際載入 QA 場景打一回合並重來）。
**第二步：首戰情境教學（已實作、已測）**：新檔 `Demo/CombatDemoTutorial.cs`（由 `CombatDemoHud` 擁有的 overlay 控制器，文案在 `CombatDemoText`）。**不進 RoundResolver、不改快照／牌庫／AI／數值，也不鎖任何操作**；只觀察 Session 狀態與實際播放的 `BattleEvent`。四節點（左側面板＋黃銅空心框與箭頭指向目標；面板有「繼續」「跳過教學」，玩家也可直接操作、不必照順序）：①看清威脅（指向第一個敵人名牌：失序值、下回合攻擊；選目標即前進）②資源與學派（3 AP／每張 1 AP；切換學派只給「牌面已更新、沒有固定答案」的回饋，不強迫前進）③編排術式（點手牌放進槽位、目標可換；排入第一張後補充承接與三連共鳴，排兩張後前進；沒排也能按繼續）④確認施放（指向主按鈕；任何節點按下確認都直接進入結果）。結算播放中不擋畫面，**第一次真正播放到**承接（Source `residue:`）、共鳴（`Resonance`）、敵方有效攻擊（`EnemyActed` 且 >0）時，在戰場下方顯示一次短說明（4.5 秒或點掉；跳過教學後不再顯示；四節點結束後整場戰鬥仍有效）；回合結束顯示「教學完成」。戰鬥結束時全部關閉（不與結果橫幅重疊）；HUD 銷毀時停止。重看：工具列左側「？教學」（教學進行中與戰鬥結束後隱藏）。**觸發條件**：Case01 房屋 QA 只在該 QA 執行階段的第一場戰鬥自動出現（`Case01HouseQA.TutorialEnabled`／`TutorialShown`），戰敗重試不再出現；戰鬥 Demo UI QA 依 T 鍵開關，F1 重來＝新的教學狀態。降低動態（`CombatDemoOptions.ReduceMotion`）時高亮框不脈動。
**測試（第二步）**：EditMode 244/244（新增 `Case01CombatDemoTutorialTests` 7 項：四節點以「繼續」走完並進入結果與收尾、依玩家實際操作（選目標、切學派、排牌）推進且不替玩家排牌、跳過後不再出說明且可重看、說明只來自實際播放事件且每種一次、**有無教學同 seed 同操作的快照與事件序列完全一致**、戰鬥結束關閉與兩次 F1 後只有一份教學、連點只結算一回合且字級 ≥16；`Case01HouseQATests` 戰敗測試加上「首戰有教學、結束時關閉、重試不再出現、可重看」）；PlayMode 8/8（新增 Update 驅動下教學走完、重來兩次無殘留面板、只有一個 AudioListener）。教學截圖：截圖工具新增 `tutorial_*_T1～T6`。
**第三步：施放／命中演出（已實作、已測）**：新檔 `Demo/CombatDemoFx.cs`（HUD 擁有，只依實際播放到的 `BattleEvent` 驅動；3D 戰場既有的浮字、光暈、粒子照舊，**CombatArenaView 未修改**）。①**施放條**：確認後術式面板換成本次結算的牌（張數、元素、順序取自結算事件），逐張點亮並顯示事件中的主要數值（失效牌標「目標已解除」）；②**承接連線**：只在 `residue:i` 事件發生時，槽間標記改為「承接 ✓ 擬態 +N／連結 +N」；③**三連聚合**：`Resonance` 事件時三個元素符號聚向「★ 共鳴：元素×3 主要數值 ×倍率（取自規則集）」並把三張牌框成黃銅色；④**數值標籤**：名牌內（失序值 −N、傳導、連結／校正／束縛變化、解除、攻擊 N）與玩家面板內（擬態錨定 ±N、錨定值 ±N），帶深色底板，1.6 秒淡出，名牌與玩家面板同時有元素色／傷害色命中閃光；略過動畫時最多保留 12 個；⑤**回合結果**：播放結束後在術式面板顯示「本回合結果」（失序值、解除、擬態錨定、校正、連結、承接次數、共鳴、敵方吸收與錨定值變化），**只加總事件數值、不重算公式**；點擊、開始新編排或 9 秒後收起；⑥**勝負**：戰鬥結束時 Demo HUD 淡出到 20%、不攔截點擊，讓既有結果橫幅與返回按鈕成為焦點；重置後恢復；返回探索沿用 Case01 原流程。降低動態：Case01 房屋 QA 的「降低閃爍」（F8）會傳入；戰鬥 Demo UI QA 按 **M** 切換（不位移、不縮放、閃光改固定淡色、聚合直接到位，資訊完全相同）。
**測試（第三步，最終）**：EditMode 250/250（新增 `Case01CombatDemoFxTests` 6 項：施放條與實際牌一致且依序點亮、每個標籤對應一個實際事件、承接連線只在承接事件出現、共鳴聚合只在核心發出共鳴時出現且倍率取自規則、回合結果等於事件加總且與引擎錨定值一致、勝利／戰敗淡出與重置恢復、降低動態不縮放不位移且標籤序列相同、略過動畫與重來不殘留）；PlayMode 8/8（Demo QA 測試加上 Update 驅動下的施放條與回合結果）。截圖：`fx_*_01～04`（共鳴聚合、施放與標籤、敵方攻擊、回合結果、勝利淡出）。
**尚未完成／待真人驗收（戰鬥 UI 三步共同）**：全部為 batchmode＋腳本輸入，**未經真人鍵鼠試玩**（滑鼠懸停詳情、點名牌換目標、教學文字量與節奏、演出速度都需實測）。教學只在本次 QA 執行階段記住「看過」（無跨場存檔）。演出為 UI 層，沒有新增 3D 元素特效或音效（沿用既有）；結果橫幅文字仍是舊版樣式。

---

# 2026-11-08｜Case01 v0.3 實作進度
**A. 材質／燈光（已實作、已測）**：管線確認為 **Built-in Render Pipeline、Gamma 色彩空間、無 URP／後處理**。新增 `unity/Assets/Exploration/Case01Art/`：`Shaders/Case01Triplanar.shader`（Built-in Standard 光照的世界座標 triplanar Surface Shader，解決 Primitive UV 拉伸）、`Textures/`（22 張程序生成 PNG：木地板、家具木紋、灰泥、壁紙、漆面木作、織物、紙、書布、紙箱、石磚、磚牆、暗灰泥、裂隙、核脈絡、釉面，含 8 張法線貼圖）、`Materials/`（39 個 `M_*.mat`）、`Resources/Case01ArtSet.asset`（執行時載入）。重建：選單 `Shepherd/Case01/重建美術素材` 或 `-executeMethod Shepherd.Exploration.Editor.Case01ArtGenerator.Generate`（全部自製、無第三方授權）。程式：`Case01Palette`（共用資產＋本次建置擁有的衍生材質，F1／跳轉時釋放；核與裂隙線用獨立副本，不改共用資產）、`Case01ArtSet`。房屋加踢腳線、門框（第三扇門除外）、窗框／窗櫺／窗台、一樓灰泥天花板、各房吊燈（燈具與光源位置一致）、閱讀燈／檯燈／壁燈補光；環境光改三色（Trilight），離開時還原。燈光依 H 階段調整：H1 餐廳光色偏移並慢慢起伏、客廳略暗；H2 書房轉冷變暗（線索仍可讀）、樓梯平台低頻偏紫；H3 回到基準暖光（殘留物件不變）。`Case01HouseQA` Inspector 新增「降低閃爍」「驚嚇強度」「即時陰影」。只有餐廳、客廳主燈有柔和陰影。
**測試（Stage A）**：EditMode 212/212（新增 `Case01ArtTests` 6 項）、PlayMode 4/4；Unity 2022.3.18f1 batchmode，無編譯錯誤或警告。
**B. 夾層散落物＋失序體凝聚演出（已實作、已測）**：夾層四角與牆邊 9 堆散落的書、照片、紙張（無碰撞體，避開核、△○□ 門、FP-001 與通道）；H2 書房地上多了散落紙張。`Case01Manifestation`：第一次被拉進中庭時播放約 4.8 秒（E 可跳過）：①地上碎片輕震翻動 → ②漂向重心環繞 → ③兩組各 40 片碎片聚成兩個人形、既有失序體模型由小變大 → ④低頻扣合聲＋短音樂轉折；碎片留在身上成為外殼；鏡頭在演出期間拉近（玩家位置不變），之後接回原本的遭遇距離判定。不追玩家、不提前開戰、不改敵人數量／戰鬥；戰敗重試不重播；F1／跳轉不殘留。`Case01Audio`：環境（夾層／中庭低頻）、效果（翻頁、漂移、聚合、扣合；既有擠壓聲也套用）、音樂（短轉折）三組音量（`Case01HouseQA` Inspector），驚嚇強度會降低效果音；全部程式合成；視窗失去焦點時暫停、物件銷毀時停止；靜音不影響流程。**美術 QA**：選單 `Shepherd/Case01/美術 QA（H0～H3／失序體形成）`（一次性 PlayerPrefs 參數進入 Play）；F6 循環房屋 H0～H3（站在客廳）、F7 直接到中庭預覽形成（不開戰、可重複）、F8 降低閃爍（各模式都可用）。
**C. 核修復 v0.3「關係校正」（獨立 QA 模式，已實作、已測；v0.2 仍是預設）**：選單 `Shepherd/Case01/核校正 v0.3 QA`（直接從戰後核前 S50 開始），或在一般 QA 中按 **F5** 在 v0.2／v0.3 間切換（都回到 S50 方便 A/B 比較）；F1～F4 沿用目前模式。規則（`Scripts/Case01/Case01FlowV03.cs`，純邏輯）：戰後現況＝△ 錯連餐廳、○ 在餐廳／玄關之間跳動、17 不存在。核旁的**校正裝置**逐條顯示三條關係的「現況（已證實／未知）」與「記錄（推定／未知）」，未觀測前不揭露答案；舊地圖＋合照＋艾琳手記不足時列出要去哪裡查。①選錨點（△→書房／○→餐廳／17→不存在）：錯誤選項只**預演矛盾**（核光轉紅、文字說明哪條關係被擠出），路由不變、不傳送，一鍵撤銷。②第二條關係：把 ○ 多出來的「玄關」去向交給 17 號參照（另兩個選項同樣只預演、可撤銷）→ ○ 停止跳動、北牆出現 17 號門，△→書房與 17→玄關同時成立。③只要**走過其中一條**（△ 或 17）就寫回：核立即局部穩定、樓梯平台書房門錯接終止、到達後轉身看到門框歸位動畫＋低頻接合聲、燈光與 H3 生活細節回歸（殘留不變），FP-001 與前門出口照舊。夾層門框標籤隨狀態變綠並加上房間名稱（不只靠顏色）。新增狀態旗標：`case01.v03_observed_mismatch`、`v03_evidence_supported`、`v03_anchor`（同時設 route_anchor_set）、`v03_second_link`（同時設 missing_link_restored）、`v03_committed`（同時設 core_stabilized）。戰鬥、遭遇、戰敗／勝利流程不變。
**測試（Stage C，最終）**：EditMode 227/227（新增 `Case01CorrectionV03Tests` 9 項：戰後現況、證據門檻與不同調查順序、兩種錯誤錨點與兩種錯誤第二連結皆可撤銷、△＋17 同時成立、△ 或 17 任一次穿門寫回、寫回前穿門不寫回、再次進門不卡死、FP-001 不重複、v0.2 不變、F5／F1 模式切換、場景中完整校正與可見回饋）；PlayMode 6/6（新增真實 Play 下用 v0.3 走完校正並確認書房門已歸位）。
**尚未完成／待真人驗收**：所有結果皆為 batchmode＋腳本輸入，**未經真人鍵鼠試玩**（形成演出的鏡頭拉近手感、校正裝置的文字量、預演矛盾是否好懂、8～12 分鐘目標都未量測）。P1 未做：黃銅邊緣磨損、紙張破邊、布料法線細化、每本書獨立封面；沒有反射探針與 AO；音效／音樂為程式合成的簡單版本；失序體仍是既有佔位模型＋碎片外殼（正式模型掛點：`Case01HouseQA.BuildEncounter` 與 `Case01Manifestation.Shells`）；v0.3 尚未改成預設。

**測試（Stage B）**：EditMode 218/218（新增 `Case01ManifestationTests` 6 項），PlayMode 5/5（新增實際 Play 的美術 QA 啟動、跳過、離開時聲音停止；原有 S40 → 戰鬥 PlayMode 測試會實際看完形成演出再開戰）。


---

# 2026-11-08｜Case01 公開 Demo 首戰：正式戰鬥 UI＋情境式教學
使用者確認：現有戰鬥規則基本清楚，但目前 3D Combat Lab HUD 太像測試版；公開 Demo 的戰鬥必須是核心玩法與新手教學，**允許大幅重做戰鬥介面呈現，但嚴禁私改規則與卡牌數值**。
新增 Claude Code 實作任務：`docs/story/case01_seventeenth_door/CASE01_COMBAT_DEMO_UI_TUTORIAL_CLAUDE_TASK_V0_3.md`。已讀當前 `unity/Assets/Battle/UI/Arena/CombatArenaView.cs`、`CombatArenaView.Hud.cs`、`docs/UNITY_BATTLE_V0.1_SPEC.md`：目前 7 手牌／3 AP／三學派／序列／承接／三連／真實預估及敵方預告已存在。工作為 Case01 專屬正式 HUD、首戰四節點非強制教學、術式演出、獨立兩敵 QA 模式。保持既有 CombatLab3D 與 AnomalyStreetDemo、BattleController / RoundResolver、Case01 住宅與核修復流程不變。
**本輪只提交文件，未改 Unity 程式或執行測試，也未呼叫 Claude Code 實作**。其任務與同日的材質光影、失序體形成及核修復 v0.3 文檔並列，Claude 須拆成可獨立測試與提交的增量，避免同時碰同檔覆蓋。


---

# 2026-11-08｜Case01 真人試玩後 v0.3 開發任務
使用者已實際試玩室內 v0.2：音效關閉後驚嚇感大幅下降；一般調查仍可保留文字與短註解、僅 FP-001 做旋轉檢視；房屋需要正式材質／貼圖／燈光精修；失序體希望由夾層的書籍／照片／紙張凝聚成形，配特殊音效／短音樂，但**暫不追逐玩家**。核修復目前存在四問題：簡單、跑腿、成果回饋弱、因果不易理解。
本輪已新增並同步 **兩份供 Claude Code 實作的 v0.3 任務規格**：
- `docs/story/case01_seventeenth_door/CASE01_ART_PASS_AND_MANIFESTATION_CLAUDE_TASK_V0_3.md`：先做 Case01 材質光影 Art Pass，再做失序體凝聚動畫／音效；保留溫馨家居→異變侵蝕→局部修復的階段性美術；不更改戰鬥、房屋布局、現有修核規則。
- `docs/story/case01_seventeenth_door/CASE01_CORE_CORRECTION_REDESIGN_V0_3.md`：新核校正規則「比對矛盾→固定 △→書房→修正第二關係／17→玄關→一次穿門提交→可見空間復位」，先以獨立 v0.3 QA 模式提供與 v0.2 A/B 比較，**不得直接取代已運作的 v0.2**。目標是減少跑腿並提升推理與回饋。
**執行順序**：材質光照 → 形成演出；核修復 v0.3 另獨立模式實作與測試。兩份規格內的效果是**待 Claude Code 實裝**，不是本次已完成的 Unity 修改；本次僅提交 docs，未改 .cs / .unity / assets，未執行 Unity 測試，也未直接啟動 Claude Code。Claude 請讀取兩份文件、現有 main 實作及文內 QA/保護範圍，再進行測試與提交。主線 / 戰鬥 / 街區事務所本輪不改。

---

# 2026-11-08｜Case01 室內 v0.2（生活細節／H0～H3 異變／FP-001）已實裝（本段最新）
依 `CASE01_ENVIRONMENT_EXPANSION_CLAUDE_TASK_V0_2.md` 修改現有 `Case01HouseInteriorQA.unity`（入口、選單、F1～F4 不變）。**未改**：牆／門／樓梯／portal／出生點／戰鬥區／鏡頭、△○□ 記號與錨點、核三段修復與其提示文案、既有擠壓音效與觸發點、AnomalyStreetDemo、CombatLab3D、戰鬥 Core。
- **生活細節**（新檔 `Scripts/Case01/Case01HouseDecor.cs`，程式生成，圓柱／球／膠囊／薄片混用）：玄關鑰匙盤、傘架與傘、掛鉤外套、地墊；廚房調味罐、碗盤架、**茶葉盒（E 真的打開／蓋上）**、小圓桌與凳子；客廳西牆書架（數十本不同顏色高度的書）、北牆相框、閱讀燈、毛毯、植物、衣架、茶几雜物；餐廳布巾、餐墊、托盤與兩人份茶具、小櫃子；臥室床頭燈（暖光）、衣物、地上的書、衣櫃、小書桌；書房書架上的書、紅色舊冊、三個分色標籤檔案盒、文件夾、修復工具、檯燈、舊照片、地毯；樓梯平台地毯、壁燈、置物架與花瓶、掛畫、紙箱。
- **新增可調查**（短觀察顯示在準星下方，不開側邊面板；有意義的寫入日誌）：書中便箋、朋友卡片、購物清單、茶葉盒、旅行路線（艾琳的個人願望）、工作邀請信（延後工作、主動查十七號）、修復工具、檔案盒。原有主線熱區全部保留。
- **H0～H3**（玩家不在該房間時才切換，不當面硬閃；F2～F4 重建時直接套用；回訪寫入日誌並保留原始觀察；不另播驚嚇音）：H1（餐具改寫後）客廳書架最上層少兩本、相框變空白；餐廳布巾消失、北側椅子被推開、托盤只剩一個茶杯。H2（樓梯錯接後）書房書架兩端出現一模一樣的紅色舊冊、檔案盒重排；平台多兩個紙箱、掛畫歪斜下滑。H3（核穩定後）書、布巾、椅子、檔案盒、紙箱、掛畫歸位；**殘留**：客廳相框仍空白、托盤仍一個茶杯、餐桌仍一副、合照第二人影仍淡。QA 面板顯示「房屋 H0～H3」。
- **FP-001 `case01.family_photo`**：只在 `core_stabilized` 後出現在夾層（西側台座）。準星＋E 拾取 → 實物從場景移除、加入本次 QA 證物收藏與日誌 → 3D 檢視（移動滑鼠旋轉、滾輪縮放、E／Esc 收起；背面有真的鉛筆字與撕角）；之後按 I 可再檢視，J 日誌頂端列出收藏。文字明確區分「餐廳原件（前期調查，留在原處）」與「夾層的異常實體殘留」；不宣告艾琳生死或組織真相。可選：不拿也能從前門結束（出口提示會提醒）。**保存範圍：只在本次 Play 的 Session；F1 重開或重啟 Unity 後清空，尚無跨案件存檔。**
- **測試（clean copy＝git HEAD＋本次修改，Unity 2022.3.18f1 batchmode）**：EditMode 206/206（新增 `Case01EnvironmentTests` 10 項：各房物件數與形狀、新調查點可走到、茶葉盒開關、H0／H1／H2／H3 物件 active／位置、離開房間才切換、F2～F4 一致、FP-001 只拿一次／檢視／I 再看／F1 重置可再取得、不拿也能結束；原 Case01 22 項與 AnomalyStreetDemo、CombatLab3D 等既有測試同時通過）；PlayMode 4/4。1920×1080、1280×720 截圖已檢查。
- **未完成**：未經真人鍵鼠驗收（尤其 3D 檢視的滑鼠旋轉手感）；只有 FP-001 一件可拿，校正編號牌 `case01.correction_tag` 未做；H2 沒有另做新音效；物件仍是 Primitive 組合（比 v0.1 豐富但非正式美術）。

---

# 2026-11-08｜Case01 試玩回饋：住宅細節與異變 v0.2 已下達開發任務
**使用者已要求實裝，交給 Claude Code 按規格修改現有可玩室內 QA**。本輪已建立開發任務文檔 `docs/story/case01_seventeenth_door/CASE01_ENVIRONMENT_EXPANSION_CLAUDE_TASK_V0_2.md`。
**本次限定修改**：不擴建房間、不改 △／○／□ 的二樓記號、錨點與三段核修復；增加一二樓低面數生活家具／可調查物件、H0～H3 階段性可見環境差異（靜默變化和既有音效共同存在）、修復核後在不存在的夾層顯現並可拾取／於 QA 中回看 `FP-001` 家庭合照的異常實體證物。1～2 件 3D 拿起旋轉檢視屬次優先，不得阻擋主要增量。核修復後應允許玩家巡查並拾取證物，再選擇結束，不讓 EndPanel 提前鎖住。
**已核對現有工程**：`Case01HouseBuilder.cs` 程式化生成住宅、`Case01HouseQA.cs` 控制探索與戰鬥、`Case01Hud.cs` 管理日誌與調查 UI。先沿用這套實作增量，不能換掉整個系統。
**交付狀態**：本回合 GitHub **僅新增 Claude Code 開發規格與交接文件**，**沒有直接觸發 Claude 執行，也沒有改 Unity .cs / Scene 或執行 Unity 測試**。不能因此稱遊戲已完成 v0.2。Claude Code 必須按任務書在自己的環境實際修改、測試、提交 main，之後才算實裝。
**QA 既有入口**：`unity/Assets/Exploration/Scenes/Case01HouseInteriorQA.unity`／Unity 菜單 `Shepherd/Case01/開啟室內 QA 場景`；F1 原始玄關、F2 樓梯錯接、F3 夾層、F4 戰後修復。此入口尚未包含 v0.2 變更。
**GitHub**：`Timothy1007/shepherd`／`main`；本地同步 `git pull origin main`。舊 Web 的 `npm.cmd run build`、`npm.cmd run preview` 不啟動 Unity。

---

# 2026-11-07｜Case01 室內 Graybox QA v0.1 已實作（本段最新）
依 `docs/story/case01_seventeenth_door/CASE01_INTERIOR_GRAYBOX_CLAUDE_TASK_V0_1.md` 建立**可玩**的獨立 QA 場景（Claude Code 實作，已在本機 Unity 2022.3.18f1 batchmode 測試）。
- **Scene**：`unity/Assets/Exploration/Scenes/Case01HouseInteriorQA.unity`（只含一個 `Case01HouseQA` 元件，房屋、玩家、HUD 於 Play 時以程式建立；未加入 Build Settings）。選單：`Shepherd/Case01/開啟室內 QA 場景`、`重新產生室內 QA 場景`、`截圖檢查`。
- **流程（S00～S60 全段可玩）**：玄關起點 → 餐廳兩副餐具／合照 → 離開後在玩家看不到餐桌時改寫成一副，再訪時同伴通訊、日誌保留「原本兩副」→ 二樓書房（舊地圖、艾琳手記：主動研究失序＋不明來歷資料、殘缺校正記錄）→ 離開書房後書房門錯接到一樓餐廳（親自走過才記錄「路徑與標記不符」）→ 在門框 △ 下覆寫「歸位」（○／□ 為可恢復的錯誤）→ 外牆第三扇門通往不存在的夾層 → 碰核觸發一次異域反制（已歸位的門重新連錯、燈光轉紅）→ 被拉進異常中庭，走近失序體才進入**既有 CombatArenaView 嵌入式戰鬥**（現有兩敵、3 AP／7 手牌、規則與數值未改）→ 勝利回到遭遇前位置，`battle_won` 只設一次、敵人不重生；戰敗「返回檢查點重試」→ 經裂口回夾層，核三段修復：①依舊地圖＋合照補回 17（北牆出現可走的 17 號門）②核把 △／○ 去向互換，須親自走過確認後依記號選錨點（錯誤錨點送回餐廳可重試）③走過錨定後的 △ 門與 17 號門才可補缺口 → `core_stabilized`、`house_state=temporarily_stable`、房間輪廓復位、燈光轉暖、前門變成出口 → 合照最後改變、證物歸檔 → 結束畫面「房屋暫時穩定／艾琳下落未明」。
- **操作**：WASD 移動、滑鼠視角、Shift 奔跑、準星＋E 調查／互動（面板開著時對同一物件按 E 關閉）、1–3 選擇、J 日誌、Esc 釋放滑鼠；QA 跳轉 F1 S00 玄關／F2 S30 樓梯錯接／F3 S40 夾層（反制前）／F4 S50 戰後修復；前門在修復前是「QA 返回／重來」。
- **程式**：`unity/Assets/Exploration/Scripts/Case01/`（`Case01Flow` 純邏輯規則與門連結映射、`Case01Session` 最小記錄器與 13 個旗標、`Case01Texts` 暫定文案、`Case01HouseBuilder` Graybox 空間、`Case01HouseQA` 第一人稱／互動／傳送／戰鬥銜接、`Case01Hud`）。沿用既有 `FirstPersonController`、`ExploreHud`、`EncounterZone`、`ArenaArt`、`CombatArenaView`（只用已存在的公開接口）；**未修改** AnomalyStreetDemo、CombatLab3D、戰鬥 Core、卡牌數值、golden cases、SampleScene、Build Settings。戰鬥中的玩家沿用原本的 Primitive 替身。
- **測試**：EditMode 196/196（新增 Case01FlowTests 12 項、Case01HouseQATests 10 項，含用真實移動輸入從玄關走到結束的完整流程、戰敗重試、F1～F4 跳轉、隔牆不可調查、場景檔無 Missing Script、舊場景仍指向原腳本）；PlayMode 4/4（新增實際載入場景走進餐廳調查、F3 → 碰核 → 中庭 → 既有戰鬥出牌）。1920×1080 與 1280×720 截圖已檢查 E 提示、字幕、日誌、選項、QA 面板可讀。
- **尚未完成／妥協**：沒有在有視窗的 Unity 中用實體鍵盤滑鼠手動遊玩（batchmode 只能用腳本輸入；滑鼠鎖定需手動確認）；文案、核外觀、三段修復、房屋格局都是暫定，需試玩調整；聲音提示只有一段程式產生的低頻擠壓聲；沒有事務所／街區銜接、完整存檔、母親或同伴對話系統、跨案件證物保存；中庭以外的房間（廚房、客廳、臥室）只有少量可選調查；戰鬥 HUD 仍顯示 Combat Lab 的「重置戰鬥」按鈕（沿用既有 HUD）。
- **注意**：本機另有未提交的「Tripo 主角模型放進 AnomalyStreetDemo」修改與 `art-source/`，**不在本次提交內**。

---

# 2026-11-07｜已交付 Claude Code 的室內 Graybox 實作腳本
使用者希望**先讓 Claude 做可玩原型，後續再依遊玩體驗調整**。本次已在 GitHub `main` 新增：
`docs/story/case01_seventeenth_door/CASE01_INTERIOR_GRAYBOX_CLAUDE_TASK_V0_1.md`
這是**Claude Code 可直接執行的開發任務書**，不是遊戲的完成品。讀取它與 `CASE01_AUTHOR_BIBLE_V0_5.md`、`docs/UNITY_BATTLE_V0.1_SPEC.md`、`CASE01_IMPLEMENTATION.md`，先盤點現有 Unity 代碼再實作。
**首個遊玩切片**：室內一樓玄關／客廳／餐廳／廚房、二樓臥室／書房／樓梯，餐桌兩副變一副、女兒研究線索、樓梯錯接、暫定不存在的夾層核介入點、空間覆寫／錨定、異域反制、既有第三人稱卡牌戰鬥、戰後非戰鬥式核校正、固定局部穩定結尾。QA 須獨立 Scene，可重置／跳階段，不破壞 `AnomalyStreetDemo`、`CombatLab3D` 或卡牌數值。
**狀態**：GitHub 已新增的是文檔；目前**尚未建立可玩住宅 Scene、執行 Unity QA 或提供遊戲測試網址**。Claude 完工後須依任務書 commit/push main、逐項回報實際測試與未完成處。
**界線**：兩層樓與不存在的夾層、三段式修復、核視覺為 **可改的關卡假設**，非「所有異域核皆如此」的宇宙設定；艾琳生死、首次校正的秘密、人工失序組織內容仍未定案。
本地 `git pull origin main`。舊 Web 的 `npm.cmd run build`／`npm.cmd run preview` 不是 Unity 啟動命令。

---

# CURRENT HANDOFF｜2026-11-07 Case01 A v0.5 審核完成（本段最新）
**已同步至 GitHub main 的劇情文件**：新增 `docs/story/case01_seventeenth_door/CASE01_AUTHOR_BIBLE_V0_5.md`，並更新 CASE01 STORY／LEVEL_DESIGN／DIALOGUES／IMPLEMENTATION、STORY_BIBLE、MAIN_ARC、FORESHADOWING_TRACKER。請先讀**新 A 版**再看歷史 v0.3／v0.2／v0.1。
**使用者七項明確決策**：①母女既有真實傷害也有溫暖；②女兒艾琳**為研究異域而主動深入**，可能受未決的引導者／記錄吸引，非僅為鄰居犧牲；③**第一次校正涉及被隱瞞的決策**，後案揭露；④失序體是異域維持核所支撐的異常秩序時出現的具象化干預反應；⑤第一案依線索**修復舊校正術式**；⑥**固定主結局**，選擇影響對話與證物；⑦情感收束，世界觀留謎。
**世界觀方向**：失序 → 核逐漸凝結／維持異常狀態 → 異域形成相對穩定異常秩序 → 玩家威脅其穩定時失序體可能干預。這是設計框架，不是所有細節均定理；不必每次察覺異常即開戰，核不必有意識。第一人稱不同認知可透過同伴對話和少量現場物件差異呈現，不用做多組 POV。
**重要的候選而非已確認設定**：本案核可能維持「16 與 18 相鄰卻仍存 17 的殘留關聯」；玩家補完舊術式對應以穩定街道。**這個具體核解法還需使用者審核**。艾琳生死／去處、引導者身分、第一次校正的被隱瞞決策內容、母親保留記憶的原因、正式人物名字、角色台詞均未定。
**玩家故事形式**：A 版供開發者掌握因果；實機 B 版透過環境、短對話／紀錄、可操作證據和矛盾比對呈現，不做長篇灌輸。
**程式狀態**：本輪僅 docs，未改 Unity、C#、既有戰鬥規則、QA 場景、全域 UI，也未執行 Unity EditMode／PlayMode、build 或網頁 preview；沒有新的測試網址。接下來先確認候選核與術式修復的因果，再製作 B 版玩家可見片段與獨立 QA。
**本地更新**：`git pull origin main`；舊 Web 專案如需驗證可用 `npm.cmd run build`、`npm.cmd run preview`，**不是 Unity 遊戲啟動指令**。
---

# 2026-11-06｜Case01 v0.3 劇情方向已同步（本段最新）
**已確認的創作方向**：〈第十七號門〉以「母親尋找逐漸被遺忘的女兒」展開，週日晚餐／兩副餐具、房屋顯現、進入室內隨調查逐步改寫、接近真相才發生戰鬥、處理異域後帶回可跨案件回看的證物。候選副標題為《被遺忘的晚餐》。案件敘事可融合懸疑、驚悚、溫柔與冒險；人性的細節比為反轉而反轉重要。
**玩家命運干預原則**：可以提供選擇，讓玩家決定如何介入、調查、保存證物或對外說明，但**有些遺憾無法彌補，選擇不必都能救回所有人**。具體選項與分支、女兒結局、過去是否有人主動選擇、核／殘留校正原因仍需設計，**不可將提案當已定案的真相**。
**最新設計入口**：`docs/story/case01_seventeenth_door/CASE01_STORY.md` 最上方 v0.3。其他檔案以其最新標題更新段為準；下方 v0.2、v0.1 是沿革紀錄。
**下階段立刻要做**：母女兩人角色設計——外在與私下個性、母女互動與矛盾、生活細節、談吐、屋內可以被玩家觀察到的痕跡；之後才建立秘密真相時間線並更新對話與 Unity 事件。
**程式狀態**：本輪只改 `docs/`；沒有執行 Unity、建事務所／屋內場景、修改 C#、戰鬥、模型或 UI。舊 `AnomalyStreetDemo` 仍是可玩 QA 場景；Case01 新 Scene 與可執行測試網址尚不存在。
**開發分支**：`Timothy1007/shepherd` / `main`。先讀 `docs/DEVELOPMENT_HANDOFF_2026-10-20.md`（舊 Web 交接）、`docs/UNITY_BATTLE_V0.1_SPEC.md`（現行戰鬥）與目前故事文件。不得以舊段落覆蓋最新狀態。
**本地更新**：`git pull origin main`；`npm.cmd run build`、`npm.cmd run preview` 僅舊 Web 工程，非 Unity 執行方式。

---


# 2026-11-06 最新更新｜跨案件敘事與 Case01 v0.2（本段優先）
**本次已同步 GitHub main：**新增 `docs/story/MAIN_ARC.md`、`docs/story/FORESHADOWING_TRACKER.md`；修改 STORY_BIBLE 及 Case01 STORY、LEVEL_DESIGN、DIALOGUES、IMPLEMENTATION 的優先級說明。原 v0.1 內容保留在文件後段作歷史參考，不再直接作為正式故事的實作依據。

**確認的方向**：
1. 每個案件可混合懸疑／驚悚／情感／都市冒險；每案有階段性結局，但可以留跨案件回聲。
2. 事務所將保存少量可跨案檢視的異域遺留證物，未來可能改變對話／線索或增補支線；主線不能因漏拿隱藏物卡死。
3. 每個伏筆需要編號、來源、當下呈現、可能回應位置及答案狀態；未決伏筆**禁止**寫成已有最終真相。

**Case01 最新候選體驗**：事務所接母親尋女委託 → 街道調查 → 17 號樓逐漸顯現 → 進入小型 Graybox 室內探索與逐步異變 → 接近真相後失序體顯現／戰鬥 → 獨立處理異域 → 留一件跨案件證物並返事務所。**女兒真相、她是否犧牲、失序體本體與核解除條件尚未定案**。候選名『失像者／空框者』僅外觀提案，不是正式敵人分類。照片或鑰匙二選一的收集品也未定案。

**尚未實作**：事務所、房屋室內、任務／對話／證物系統及這個案件的完整遊玩流程。本輪只提交 `docs/`，沒有執行 Unity EditMode／PlayMode 或截圖 QA；舊可玩街區仍應保留。

**下一步**：先完成 Case01 室內關鍵線索、失序動機、核之處理、結局的因果設計；再同步重寫對話節點與完整實作 state machine。Claude 可先做獨立通用互動 QA，但不可依 v0.1 的『街口開戰→拾鑰匙』直接做新版主線。

**本地同步**：`git pull origin main`；`npm.cmd run build`／`npm.cmd run preview` 是舊 Web 測試指令，非 Unity 遊戲運行方式。

---

## 以下為先前交接記錄（仍保留，但受本段新決策覆蓋）

# 《牧羊人：荒野之歌》CURRENT HANDOFF
更新日期：2026-11-06｜正式 Repo：`Timothy1007/shepherd`｜Branch：`main`

> **每次新對話先讀這份文件。** 它記錄最新跨對話進度與設計決策；有衝突時依最新已確認的專項規格，不以舊桌遊交接推翻 Unity 戰鬥。
> 此份內容截至本次 GitHub 設計文件提交；**本回合只新增文件，不代表已在 Unity 實作主線。**

## 1. 本輪完成
- 新增 `docs/story/STORY_BIBLE.md`：已確認世界觀與候選設定分層。
- 新增 `docs/story/case01_seventeenth_door/CASE01_STORY.md`：〈第十七號門〉案件完整節點草案。
- 新增 `docs/story/case01_seventeenth_door/CASE01_LEVEL_DESIGN.md`：場景、線索、折返、戰鬥、核、結案與 QA 條件。
- 新增 `docs/story/case01_seventeenth_door/CASE01_DIALOGUES.md`：逐段對話／調查文字 ID 初稿。
- 新增 `docs/story/case01_seventeenth_door/CASE01_IMPLEMENTATION.md`：供 Claude Code 的架構邊界與分期實作要求。
- 本輪未修改 C#、Unity Scene、模型、卡牌效果、測試資料或正式遊戲 UI。

## 2. 目前已確認並應沿用的產品方向
- 正式專案在 `main`；`v2` 舊測試版不得覆蓋 `main`。
- Unity 2022.3.18f1；3D 異域探索採**第一人稱**；卡牌戰鬥採**第三人稱戰術鏡頭**；戰鬥後返回探索。
- 現有可玩場景：`unity/Assets/Exploration/Scenes/AnomalyStreetDemo.unity`。現有 `CombatLab3D` 保留為戰鬥 QA。
- 整體仍先使用 Graybox 及舊角色佔位，風格化半寫實的 Tripo 主角模型保留作將來替換，不優先精修，不改場景美術風格。
- 戰鬥依 `docs/UNITY_BATTLE_V0.1_SPEC.md`：三元素燃素／基體／擬合劑、暫稱三學派實在論／過程哲學／關係論、每回合可換學派、3 AP、7 手牌、27 張試玩牌庫、承接與三連。數值目前不因單次試玩感受而改。
- 事務所是主角的家與未來同伴據點；初版 Demo 從**主角已在事務所**開始，不立即製作加入事務所的前傳。
- 第一案件先用同一個 Graybox 街區做調查、遭遇、核處理，不需要新建完整城市。

## 3. 尚未定案，請勿當作事實
- 「第十七號門」名稱、鑰匙作為核的載體、街道折返、三線索、結尾筆記：**新提案，待使用者逐項審核**。
- 失序起源、牧羊人制度、主角加入事務所前史、同伴姓名與背景、正式城市／組織名。
- 核的普遍定義、是否必有物理邊界、失序體真實本質、官方說法的真偽。
- 三學派正式名稱（曾討論候選：原律／恆續／共軛；正典／恆續／繫律；歸正／迭代／轉導）。
- 不要將舊版『耕耘／守望／收割』或『羊／糧／錢』誤認為目前 Unity 規則。

## 4. 已有技術實作 vs 尚未實作
| 項目 | 狀態 |
| --- | --- |
| Unity v0.1 戰鬥 Core、卡牌及預覽 | 既有實作（依 GitHub main 及先前測試） |
| CombatLab3D 戰鬥場景 | 既有測試場景 |
| AnomalyStreetDemo 第一人稱街區探索與戰鬥銜接 | 既有測試場景 |
| Tripo 外部角色的測試匯入 | 本機 Claude Code 曾回報可用；**本輪未重新驗證是否已同步至 main** |
| 事務所可玩 Scene | 未實作 |
| 跨 Scene 任務進度／互動／對話／調查手冊 | 尚未實作（本輪僅設計文件） |
| 第十七號門事件／核／序章入口 | 尚未實作（本輪僅設計文件） |
| 完整 Demo 的 PlayMode 與實機測試 | 尚未開始 |

## 5. 下一個開發階段
1. **先由使用者審核** Case01 故事與核、邊界、搭檔、結尾伏筆；修正文案後標記已採用。
2. 交由 Claude Code 依 `CASE01_IMPLEMENTATION.md` 的 Phase A 建立獨立小型 QA：第一人稱互動、委託、通訊／對話、線索、跨 Scene 旗標；不得直接覆寫既有可玩場景。
3. QA 通過後進行 Phase B：灰盒事務所 → 街區案件 → 現有戰鬥 → 核 → 返回事務所。
4. 最後 Phase C：文本／操作／鏡頭／特效與試玩打磨。
5. 每階段更新本文件與相關故事設計；實際測試／提交狀態須以工具結果為準。

## 6. 對新對話的開場指令
「請閱讀 `docs/CURRENT_HANDOFF.md`、`docs/story/STORY_BIBLE.md`、`docs/story/case01_seventeenth_door/` 全部文件和 `docs/UNITY_BATTLE_V0.1_SPEC.md`，先告訴我哪些已定案、哪些待審、Unity 已實作到哪。不要修改程式，除非我本回合要求修改。專案 `Timothy1007/shepherd` 的 `main` 是唯一正式來源。接著繼續我們的第一案件設計／實作。」

## 7. 測試與本機命令備忘
- 本輪**文件變更，不需 npm 或 Unity build**，所以不應宣稱跑過 PlayMode 或遊戲畫面。
- GitHub 最新提交 SHA：以本輪 GitHub create_file 工具最後返回的 commit 為準；不要將本文件硬寫一個會過時的 SHA。
- 新增故事的 QA 場景／遊玩入口目前**不存在**，測試場景仍是 `unity/Assets/Exploration/Scenes/AnomalyStreetDemo.unity`。
- 本地更新：`git pull origin main`。舊網頁專案需要時再用 `npm.cmd run build`／`npm.cmd run preview`；這兩條**不是 Unity 場景的啟動指令**。
