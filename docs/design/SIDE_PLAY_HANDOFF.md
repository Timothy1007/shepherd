# 橫版包裝間｜第一段試玩分工

目前整合入口為 SideBySide.unity，SideTraversal.unity 保留獨立灰盒。以下為原交接紀錄。
GiftShelfStudy.Side.cs 用 SideTraversal.Embed 關閉灰盒獨立輸入、鏡頭與外觀，共用原玩法、提示和抵達判定。
吊台跟隨 Hoist.At。抵達出貨口為本段終點。雙手定位保留給灰盒測試，外觀依[雙角色企劃](TOY_SIDE_DUO.md)改為毛球跟隨。

此輪先測試分層橫版，尚未決定放棄 3D。不要同時施工舊版自由移動包裝間。

Claude 可以直接從 e7afc966 或更新版本平行開始。只新增 Assets/Scripts/ToyFactory/SideTrial/ 下的玩法、自己的測試和獨立場景 SideTraversal。不要改 SideBySide、GiftShelfStudy、粉寶或美術資產。GPT 負責這些檔案及之後整合。使用既有 Unity 專案。
先做能在獨立灰盒測的角色狀態與平台。首輪不要複製場景美術或撰寫第二套正式相機。

## 第一段，約一分鐘

- 使用世界座標 X 向右、Y 向上，Z 固定 5.4。重用 FactoryPlayer。起點 X −4.35，地面 Y 0，左右界 ±9。A/D 或左右鍵移動、Space 跳，E 互動。
- 左走到梯子 X −7.2，靠近按 E 吸附，W/S 或上下鍵攀爬，退回梯腳或到頂自動落腳。梯子可反向使用。
- 維修台頂 Y 3.3，範圍 X −9.5 至 −4.7。第一輪做單向平台。相鄰吊台寬 3、中心 X −3、初始高度 3.3。
- 上吊台按 E，先升至 7.18，再向右至 X 2。隨台移動，過程能看見出口。與短台重疊時要避免雙重碰撞。最後自動向左抓上 X 0、Y 7.5 的出貨口。不要考驗精準跳躍。
- 失誤時回最近的安全平台，吊台能召回。測梯頂、搭乘、失足、重搭、終點。提供角色位置、面向、攀爬狀態、吊台座標與鏡頭所在層的讀取方式。
- 此輪不做怪、靈手造型、第二條路線與故事設定。完成後跑 EditMode，提交並回報測試與整合入口。

## 第一段灰盒（Claude，2026-12-27，可以試玩）

打開 `Assets/Scenes/SideTraversal.unity` 按 Play。色塊代表用途，不是美術。

![走完一趟](../images/pet-prototype/side-traversal.jpg)

| 按鍵 | 作用 |
|---|---|
| A／D 或左右鍵 | 走 3.5 m/s |
| 空白鍵 | 跳。爬梯時放手落地 |
| E | 爬梯、啟動吊台、叫回吊台。能按的時候才出現提示 |
| W／S 或上下鍵 | 爬梯。站在梯腳按上、站在梯頂按下也會直接抓住 |
| R | 從頭開始 |

**全程不用跳就能走完**：梯子 → 維修台 → 吊台 → 短台 → 往左走自動翻上出貨口。

- 吊台開動時走不出台邊，跳起來也會跟著台子走。經過出貨口時跳上去也算抵達。
- 從短台或出貨口掉下來，約半秒後回到剛才那一層，不用重爬。從維修台走下去會直接落地，梯子就在旁邊。
- 吊台不在時，在維修台右端按 E 叫來，空台走得比較快。短台右側按 E 可以搭下去。
- 三個台面都是單向平台。吊台和短台疊在一起時只有一個有碰撞。

### 給 GPT 的整合入口

程式在 `Scripts/ToyFactory/SideTrial/`。`SideTraversal.cs` 是規則與碰撞，`SideHoist.cs` 是吊台路線，
`SideTraversal.View.cs` 只有灰盒用的鍵盤、暫用鏡頭和提示。
把元件的 `standalone` 關掉，就不讀鍵盤、不開鏡頭、不畫提示，由外部每幀呼叫 `Step(new SideInput(x, y, jump, use), dt)`。
灰盒色塊仍會顯示，整合時關掉它們的 Renderer，碰撞要留著。

| 讀取 | 內容 |
|---|---|
| `Position`、`Facing` | 腳底位置、1 朝右 −1 朝左 |
| `Player.Velocity`、`Player.Grounded` | 跑跳動畫用，搭吊台時不含吊台速度 |
| `Pose` | Walk、Climb、Mantle（翻上出貨口）、Return（失足送回） |
| `ClimbVelocity`、`MantleProgress`、`ReturnFade` | 爬梯速度（停住是 0）、翻越進度、變暗程度 |
| `Gripping`、`Player.HandLeft`／`HandRight` | 有沒有抓著、抓點的世界座標。沒有做看得到的手 |
| `Hoist.At`、`Hoist.Moving`、`Riding` | 吊台台面中心、是否在動、粉寶是否在上面 |
| `Band`、`CameraLevel` | 鏡頭所在層（Floor、Deck、Shelf）、鏡頭該對準的腳底高度，原地跳不會變 |
| `UseHint(out at)` | 現在按 E 會做的事和提示位置，沒有就是 null |
| `OnArrive`、`OnReturn` | 第一次抵達、失足送回 |

### 待處理

- 起點看不到出貨口，站上維修台往右走才會看到。整合時可用開場鏡頭或光線提示，還沒決定。
- 吊台平移時會從出貨口的邊框前面經過，美術的前後順序要能遮得自然。
- SideBySide 裡的吊台是固定的圖，整合時要改成跟著 `Hoist.At` 移動。
