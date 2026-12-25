# 包裝間｜貨架與粉寶的尺度試看

在 pet-prototype 打開 `Assets/Scenes/GiftShelfStudy.unity`，按 Play 才會生成畫面。與 ToyFactoryGreybox 分開，沿用粉寶、移動和跟隨鏡頭。

依[開場企劃](TOY_OPENING.md)的預定尺寸，地面 36 × 30 公尺，貨架暫時佔滿 36 公尺寬，分九格、十層，總高 15 公尺。
第六層中央離地 7.5 公尺，左側薄荷綠、右側黃色，紅色緞帶標示空位。只讓空位透亮，不加光柱。
貨架前暫用整面碰撞，透光處是色板，沒有穿越、掉落演出、攀爬路線或其他設施。

- V 切換固定全景與跟隨。先按 R 復位再按 V，可從起點比較比例。
- G 切換中央禮盒有無。WASD 走動、Shift 加速、空白鍵跳躍、方向鍵或按住滑鼠右鍵轉視角，C 回正。

![全景](../images/pet-prototype/gift-shelf-wide.png)
![跟隨視角](../images/pet-prototype/gift-shelf-play.png)
![走近貨架](../images/pet-prototype/gift-shelf-close.png)

模型由 `tools/blender/gift_shelf/build.py` 產生。24 組包裝排列共用網格，紙張花紋由 GiftPaper 著色器繪製。
