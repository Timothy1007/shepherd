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

![全景](../images/pet-prototype/gift-shelf-wide.png)
![跟隨視角](../images/pet-prototype/gift-shelf-play.png)
![走近貨架](../images/pet-prototype/gift-shelf-close.png)

模型由 `tools/blender/gift_shelf/build.py` 產生。24 組包裝排列共用網格，紙張花紋由 GiftPaper 著色器繪製。
