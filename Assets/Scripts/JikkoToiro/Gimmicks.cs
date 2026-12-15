using System.Collections.Generic;
using UnityEngine;

namespace JikkoToiro
{
    // =====================================================================================
    // 追加ステージ(各色 4〜7)用の仕掛け。どれも親(ステージ)から見たローカル座標で動くので、
    // ステージを複製したり別の場所に置いたりしても同じように動く。
    // =====================================================================================

    /// <summary>当たり判定の摩擦。実行時に作る(シーンには保存しない)。</summary>
    public static class PhysMats
    {
        static PhysicsMaterial slip, grip, smooth;

        /// <summary>摩擦なし。氷・すべる坂・凍って滑る箱。</summary>
        public static PhysicsMaterial Slip => slip != null ? slip : slip = new PhysicsMaterial("Slip")
        {
            dynamicFriction = 0f, staticFriction = 0f, bounciness = 0f,
            frictionCombine = PhysicsMaterialCombine.Minimum, bounceCombine = PhysicsMaterialCombine.Minimum,
        };

        /// <summary>
        /// よく滑る(少しだけ摩擦あり)。オニキスに引かれている間の物に使う。
        /// 物理エンジンの摩擦は押し付けられると強く効き(標準の摩擦の約2倍)、引いても動かなくなるため。
        /// </summary>
        public static PhysicsMaterial Smooth => smooth != null ? smooth : smooth = new PhysicsMaterial("Smooth")
        {
            dynamicFriction = 0.12f, staticFriction = 0.12f, bounciness = 0f,
            frictionCombine = PhysicsMaterialCombine.Minimum, bounceCombine = PhysicsMaterialCombine.Minimum,
        };

        /// <summary>よく止まる。重化(ガーネット)した物は坂でも滑り落ちない。</summary>
        public static PhysicsMaterial Grip => grip != null ? grip : grip = new PhysicsMaterial("Grip")
        {
            dynamicFriction = 1.2f, staticFriction = 1.2f, bounciness = 0f,
            frictionCombine = PhysicsMaterialCombine.Maximum, bounceCombine = PhysicsMaterialCombine.Minimum,
        };
    }
}
