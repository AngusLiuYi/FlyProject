namespace Framework.Core
{
    /// <summary>
    /// 全局联锁标志（U5：一个全局变量）。
    /// 急停 DI 反馈置位，流程层在扫描中读取后进入异常态收尾（T3 定稿）。
    /// 仅作软件联锁 / 记录 / 报警，不执行急停；安全由安全继电器硬切 STO 保证（B18，第 9 节）。
    /// volatile 保证多线程读写可见性。
    /// </summary>
    public static class RuntimeFlags
    {
        /// <summary>急停联锁标志：true 表示已进入急停联锁状态</summary>
        public static volatile bool EstopInterlock;
    }
}
