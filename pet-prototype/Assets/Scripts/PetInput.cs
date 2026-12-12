using UnityEngine;

namespace PetProto
{
    /// <summary>一幀的玩家輸入（測試直接餵這個，不經過 Unity 的 Input）。</summary>
    public struct PetInput
    {
        /// <summary>移動（WASD）：x＝畫面左右、y＝畫面上下。</summary>
        public Vector2 Move;
        /// <summary>F：提燈開／關（異域裡照出現實）。</summary>
        public bool Light;
        /// <summary>（固定鏡頭後不再使用）</summary>
        public Vector2 Look;
        /// <summary>這一幀按下閃避（空白鍵）。</summary>
        public bool Dodge;
        /// <summary>鏡頭遠近（滾輪）。</summary>
        public float Zoom;
        /// <summary>這一幀按下 E（撿起／放下／救寵物）。</summary>
        public bool Grab;
        /// <summary>E 按住中（開物資箱）。</summary>
        public bool GrabHeld;
        /// <summary>這一幀按下 Q（叫寵物回來）。</summary>
        public bool Call;
        /// <summary>這一幀按下 F（三顆球：拆開＝最上面那顆跳下來）。</summary>
        public bool Split;
        /// <summary>這一幀按下 Tab（三顆球：改操控另一疊）。</summary>
        public bool Switch;
        /// <summary>這一幀選了哪顆來操控（1＝大、2＝中、3＝小；按 1/2/3 或點那顆球）。0＝沒選。</summary>
        public int SelectBall;
        /// <summary>按住 Shift：奔跑（赤土高原、整區灰盒）。</summary>
        public bool Run;
        /// <summary>這一幀按下 R（重來）。</summary>
        public bool Restart;
        /// <summary>滑鼠指著的地面位置（角色面向這裡；攻擊、丟東西的方向）。</summary>
        public bool HasAim;
        public Vector3 Aim;
        /// <summary>這一幀按下左鍵：點地面＝走過去、點怪＝提燈優先打牠、點石頭／箱子＝走過去撿／開；拿著東西＝丟向 Aim（太遠＝走過去）。</summary>
        public bool Primary;
        /// <summary>左鍵按住中（按住走路＝一直跟著滑鼠走）。</summary>
        public bool PrimaryHeld;

        public static PetInput None => default;

        public static PetInput AimAt(Vector3 point, bool primary = false) => new PetInput { HasAim = true, Aim = point, Primary = primary };
    }
}
