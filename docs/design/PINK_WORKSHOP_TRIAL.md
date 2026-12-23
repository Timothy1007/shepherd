# 粉寶工坊外觀試玩

開啟 `pet-prototype/Assets/Scenes/PetPrototype.unity` 後按 Play。沿用原本操作，Editor 的 F9 可檢視背後視角。

- 工坊操控中的一疊顯示為一隻高約 0.78 公尺的粉寶。保留解謎用的落單陶球、碰撞、燈光與分合狀態。球飛行、離場和滾動演出會切回陶球。
- 仰頭、呼吸、移動時袖子前後擺動與耳尖跟隨由 PinkWorkshop 驅動。兩隻袖子各有三節骨架。目前沒有地面接觸解算、伸手互動或攻擊動畫。
- 試用粉色布袖、眼睛高光、腮紅及背部星形補丁。PinkPlush 用頂點色與靜止姿勢 UV 表現布紋，尚未加立體絨毛。
- 從原始粉寶 V1 GLB 重建時，使用 Blender 5.2 執行 `blender -b --factory-startup -P tools/blender/pink_workshop/build.py -- "粉寶V1 (1).glb"`。需自行保留原檔，原始高模未納入版本庫。
- 這支腳本依粉寶的體型和臉部貼圖設定。其他角色可沿用匯入、蒙皮及材質流程，需另訂輪廓、骨架和權重。
