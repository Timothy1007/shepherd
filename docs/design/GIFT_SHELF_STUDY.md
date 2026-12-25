# 包裝間｜貨架與粉寶的尺度試看

在 pet-prototype 打開 `Assets/Scenes/GiftShelfStudy.unity`，按 Play 才會生成畫面。與 ToyFactoryGreybox 分開，沿用粉寶、移動和跟隨鏡頭。

依[開場企劃](TOY_OPENING.md)的預定尺寸，地面 36 × 30 公尺，貨架暫時佔滿 36 公尺寬，分九格、十層，總高 15 公尺。
第六層中央離地 7.5 公尺，左側薄荷綠、右側黃色，紅色緞帶標示空位。只讓空位透亮，不加光柱。
貨架前暫用整面碰撞，透光處是色板，沒有穿越、掉落演出、攀爬路線或其他設施。

- V 切換固定全景與跟隨。先按 R 復位再按 V，可從起點比較比例。
- G 切換中央禮盒有無。WASD 依畫面方向移動、Shift 加速、空白鍵跳躍。
- 跟隨模式直接移動滑鼠即可水平環看、抬頭或低頭。方向鍵同樣可轉向，滾輪調距離，C 回到粉寶背後。走動只帶動鏡頭的位置，橫走或倒退都不自動轉向。
- Esc 釋放游標，點一下遊戲畫面恢復。按住左 Alt 暫時釋放。V 全景維持固定構圖。
- 只在這個場景試用 ShelfOrbit，ToyFactoryGreybox 仍使用原本的 FactoryFollow。以下是初版構圖參考。

## 第三版實機｜包裝間的採光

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
