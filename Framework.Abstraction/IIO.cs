using System.Collections.Generic;

namespace Framework.Abstraction
{
    /// <summary>
    /// IO 接口。按逻辑名访问，不写死物理地址；
    /// 逻辑名到 DI/DO 点的映射由项目 Config 中的 SignalMap 决定（B9 / 第 9 节）。
    /// 契约表的 ReadDI / ReadDO / WriteDO 由下面按逻辑名的 Read / Write 统一承担，
    /// 不重复定义同义成员（ponytail）。
    /// </summary>
    public interface IIO
    {
        /// <summary>按逻辑名读取输入点</summary>
        bool Read(string name);

        /// <summary>按逻辑名写入输出点</summary>
        OperationResult Write(string name, bool value);

        /// <summary>强制某点为指定值；强制必须留痕（第 7 节）</summary>
        OperationResult Force(string name, bool value);

        /// <summary>解除强制</summary>
        OperationResult ReleaseForce(string name);

        /// <summary>读取全部点位当前值，键为逻辑名</summary>
        Dictionary<string, bool> ReadAll();
    }
}
