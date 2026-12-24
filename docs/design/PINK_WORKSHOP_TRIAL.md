# 粉寶工坊外觀試玩

## 玩偶王國灰盒

開啟 `Assets/Scenes/ToyFactoryGreybox.unity` 按 Play。粉寶會自動換成 PinkGhost。
頭頂填充加厚，圓耳尖接近等高。面具和眼睛接近水平，上緣留出一段粉色額頭。跑動時頭部抵消大部分身體側傾。
正面腰側接近直線，側面保留原本的填充厚度。袖根和身體同色，肩頭跟著身體，袖口仍由左右各自的骨架帶動。
從側面觀察起步、急停和跳躍。枕頭身體先移動，寬袖口稍後跟上，落地時身體短暫壓扁。
袖子依角色腳底高度模擬拖地，沒有逐點偵測台階。

### 靈手與加速動作

用 Blender 執行 `tools/blender/pink_hand/build.py` 生成 PinkSpirit 手掌。
PinkGhost 讀取雙手狀態，PinkSpirit 負責手掌和彎曲的手臂，原互動定位點、物件位置和碰撞仍由 FactoryHands 控制。
空手時藏在袖中，抓小物時伸手、回拉，投擲時向前送。搬箱時雙手扶住兩側，身體往後仰，放下後收回。
掌指目前是一體成形，尚未逐指貼合。持續拉動機關等第一趟玩法定案再接。

試玩時可拿廣場上的空線軸、投向靶板，再到拱門旁搬箱及放下。加速姿勢依實際速度混合，約 5.4 m/s 時完全前傾，
耳角後擺、袖口拖得更遠。Shift 和輔助投擲由 Claude 接入，詳見[操作交接](TOY_CAMERA_INPUT.md)。

用 Blender 執行 `tools/blender/pink_workshop/build.py` 並傳入 `--ghost` 生成新版。

## 原型工坊 A/B

開啟 `pet-prototype/Assets/Scenes/PetPrototype.unity` 後按 Play。沿用原本操作，Editor 的 F9 可檢視背後視角。

在工坊執行中選「PetProto → 工坊切換粉寶造型」。預設 A 為 Tripo 原模改造版（PinkWorkshop），B 是 Blender 直接建模的枕頭版（PinkCushion）。再選一次切回 A。只換外觀，退出 Play 後不會記住選擇。

兩版使用同一套步態及布料。試走時先看正面眨眼、袖口縫線，再左右往返、轉身和急停。移動距離控制步頻，速度帶動前傾和壓縮，袖子分三段延遲擺動。停步時袖子有回彈。落差反應取自角色垂直位移，尚未串接新箱庭的跳躍或靈手操作。

- 工坊操控中的一疊顯示為一隻高約 0.78 公尺的粉寶。保留解謎用的落單陶球、碰撞、燈光與分合狀態。球飛行、離場和滾動演出會切回陶球。
- 仰頭、呼吸、移動時袖子前後擺動與耳尖跟隨由 PinkWorkshop 驅動。兩隻袖子各有三節骨架。目前沒有地面接觸解算、伸手互動或攻擊動畫。
- 試用粉色布袖、眼睛高光、腮紅及背部星形補丁。PinkPlush 用頂點色與靜止姿勢 UV 表現布紋，尚未加立體絨毛。
- 從原始粉寶 V1 GLB 重建時，使用 Blender 5.2 執行 `blender -b --factory-startup -P tools/blender/pink_workshop/build.py -- "粉寶V1 (1).glb"`。需自行保留原檔，原始高模未納入版本庫。
- 直接生成 B 版可執行 `blender -b --factory-startup -P tools/blender/pink_workshop/build.py -- --handmade`。可在參數最後指定專案外的 .fbx 路徑，另存同名 .blend。角色上色及布紋以 Unity 中的 PinkPlush 為準。
- 這支腳本依粉寶的體型和臉部貼圖設定。其他角色可沿用匯入、蒙皮及材質流程，需另訂輪廓、骨架和權重。
