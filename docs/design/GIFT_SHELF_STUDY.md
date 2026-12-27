# 包裝間｜貨架與粉寶的尺度試看

## 橫向鏡頭試看

獨立開啟 `Assets/Scenes/SideBySide.unity` 後按 Play，建議 16:9。原 GiftShelfStudy 與玩法灰盒保留。
Tab 在同一位置切換 2D 與 2.5D，A／D 或左右鍵移動，空白鍵跳，V 看全景，R 回起點。2.5D 時按 M 可試原有立體粉寶。
兩版共用橫向移動控制、角色尺寸及視野中心。每幀先跟隨 72% 的水平位移，再平滑追上剩餘距離（0.085 秒），依位移方向預看最多 0.38 公尺。
16:9 鏡頭中心可到左右 8.05 公尺，讓起點至左梯的路也能跟隨。左右可走範圍仍為 9 公尺。2D 側邊補暗櫃，前景降低對比並加強柔焦。
跳躍不抬鏡頭，房間兩端仍限位。V 全景固定。爬梯和搭乘時跟隨 SideTraversal 的 CameraLevel。
預設 [2D 分層實機](../images/pet-prototype/dispatch-layers.png) 將遠城、機械、貨架、地板、近景拆開，移動時可觀察視差與浮塵。
[2.5D 實機](../images/pet-prototype/dispatch-depth.png) 保留立體貨架與 8 度俯角透視。兩版共用粉寶跑跳動畫。
待機使用 SidePillow 原圖等比縮放，旋轉 9 度讓雙袖落地。跑步恢復六格，依各格耳尖到落腳點的高度收小起伏，保留跳躍圖。
靈手從耳下側面伸出。爬梯和翻上出口時用雙手定位點，平時維持拖地的粉紅袖子。
使用平面角色時按 F 可預覽單隻藍色靈手伸出、收回，尚無抓取判定。E 留給玩法互動。
已整合[第一段玩法](SIDE_PLAY_HANDOFF.md)。往左走到梯前按 E、按 W 到頂，往右走到吊台按 E，到站往左走，自動翻上出口。
S 可往下爬，梯上空白鍵放手。2.5D 的景深只影響外觀，碰撞維持固定平面。

### 初版靜態對照存檔

| 視角 | 2D | 2.5D |
|---|---|---|
| 跟隨 | [實機](../images/pet-prototype/side-2d.png) | [實機](../images/pet-prototype/side-25d.png) |
| 全景 | [實機](../images/pet-prototype/side-2d-wide.png) | [實機](../images/pet-prototype/side-25d-wide.png) |

## 原第三人稱場景

在 pet-prototype 打開 `Assets/Scenes/GiftShelfStudy.unity`，按 Play 才會生成畫面。與 ToyFactoryGreybox 分開，沿用粉寶、移動和跟隨鏡頭。

## 第五版｜縮小包裝間

獨立場景預設 Compact Room 開啟，地面 20 × 18 公尺，五格十層。停止播放後，在 GiftShelfStudy 元件取消勾選再按 Play，可對照第四版的 36 × 30 公尺、九格十層。
兩版禮物、粉寶、梯子和平台一樣大。頂棚仍高 20 公尺，架高 15 公尺。先比較走動距離，之後再決定要不要降低頂棚。
詳見[給 Claude 的試玩施工單](COMPACT_DISPATCH_HANDOFF.md)和[開場企劃](TOY_OPENING.md)。

![小版全景](../images/pet-prototype/compact-dispatch-wide.png)
![小版跟隨視角](../images/pet-prototype/compact-dispatch-play.png)
第六層中央離地 7.5 公尺，左側薄荷綠、右側黃色，紅色緞帶標示空位。只讓空位透亮，不加光柱。
貨架前暫用整面碰撞，背板已開孔。機械、梯子與遠景皆為靜態美術試擺，沒有碰撞或互動，不能實際通關。

- V 切換固定全景與跟隨。先按 R 復位再按 V，可從起點比較比例。
- G 切換中央禮盒有無。WASD 依畫面方向移動、Shift 加速、空白鍵跳躍。
- 跟隨模式直接移動滑鼠即可水平環看、抬頭或低頭。方向鍵同樣可轉向，滾輪調距離，C 回到粉寶背後。走動只帶動鏡頭的位置，橫走或倒退都不自動轉向。
- Esc 釋放游標，點一下遊戲畫面恢復。按住左 Alt 暫時釋放。V 全景維持固定構圖。
- 只在這個場景試用 ShelfOrbit，ToyFactoryGreybox 仍使用原本的 FactoryFollow。以下是初版構圖參考。

## 第四版實機｜出貨口與王國中庭

這是王國邊上的一個包裝作業間。側邊拱廊連向別的倉間。中央的空格曾經是朝中庭的出貨口，
開口後面有橋和用禮盒改建的住家。這是用視差測試銜接的局部佈景，並未建立整座王國。
採光改為冷暗環境色與局部淡紫光，DreamStudy 的光源形狀先佔位。後續可單換燈具。

左側候選路線由帶輪斜梯上到 3.3 公尺的維修台，雙軌吊台在同一高度接貨。
先垂直升到 7.18 公尺，再平移到中央，與前緣短台交接。剩下 32 公分可試靈手翻上。
這是動線提案，尚未驗證可玩性。右側留空，可試接輸送線從側廊送達，兩路獨立抵達。
不以這次試擺取代原灰盒或決定推車提案的去留。

![正面全景](../images/pet-prototype/dispatch-wide.png)
![吊台與側廊](../images/pet-prototype/dispatch-side.png)
![檢查鏡位看向中庭](../images/pet-prototype/dispatch-gap.png)

## 第三版實機｜舊採光對照

維持 36 × 30 公尺內框，天花板先選 20 公尺。側牆高拱窗、後方整排窗戶與架頂小窗採用漸層玻璃。
橫向桁架下緣高 16.63 公尺，與架頂相差 1.63 公尺，之後規劃吊車須核對軌道淨空。
牆側有柱腳，走動和跟隨鏡頭會提前避讓。全景鏡位往內挪，避免穿過後牆。

窗影由 GiftPaper 依世界座標投在地面、貨架與盒面。這是固定午後採光，沒有窗外場景，
也沒有動態遮光。後續新增機械與角色若要投下同方向陰影，需另接陰影處理。吊車和梯子尚未放置。

![側面檢查鏡位](../images/pet-prototype/gift-hall-side.png)
![V 全景](../images/pet-prototype/gift-hall-wide.png)
![反向檢查鏡位](../images/pet-prototype/gift-hall-reverse.png)

## 第二版實機

九個架位加了編號牌，承重柱、層高和中央空位仍沿用原尺寸。盒子前後錯開，部分側傾或疊放。
加入圓筒、六角盒、愛心鐵盒、長扁盒和垂帶。架子表面有褪色、積灰及局部掉漆。
中央的薄荷色與黃色盒往空位斜，兩個小圓盒滑到前緣。紅帶從架邊垂到下層。
G 只切換中央盒子，周圍的禮物沒有動態復位。

![第二版全景](../images/pet-prototype/gift-shelf-v2-wide.png)
![第二版近景](../images/pet-prototype/gift-shelf-v2-close.png)
![空位特寫，檢查用鏡位](../images/pet-prototype/gift-shelf-v2-gap.png)

## 上架設備提案，尚未定案或實作

包裝線右側可試升降台，貨架上方留給沿架左右移動的吊車，搬運較重的貨物。
直梯可以用在側邊短距離維修，先保留中間的推車彈射和輸送線落點。粉寶空手到達邊緣可試靈手抓邊翻上，
搬大箱時先放上平台再同行。試做時先量落點淨空和鏡頭避讓，再決定移除哪幾組禮物。
本次未加入設備、可爬碰撞、動作或能力。完整上架方案仍看開場企劃。

## 初版比較

![全景](../images/pet-prototype/gift-shelf-wide.png)
![跟隨視角](../images/pet-prototype/gift-shelf-play.png)
![走近貨架](../images/pet-prototype/gift-shelf-close.png)

模型由 `tools/blender/gift_shelf/build.py` 產生。24 組包裝排列共用網格，紙張花紋由 GiftPaper 著色器繪製。
