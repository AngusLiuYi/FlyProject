using System;

namespace Framework.Blocks
{
    /// <summary>
    /// 数据转换类：无状态纯函数集合。依据 v2.0 正式版第 6 节分类表「数据转换类建议全进，最常用」、
    /// 「纯函数块可脱离硬件单测」，以及「通讯辅助类可选、不写具体协议」。
    /// DD5：ponytail: 纯函数不为凑统一契约套 Execute 壳，直接给静态方法；只覆盖最常用几项，
    /// 字节数组拆拼 / 字符编码 / CRC 等留到确需时再加（B16 可插拔解析器思路不变）。
    /// 输入校验不简化（ponytail 例外：不简化输入校验 / 错误处理 / 安全）。
    /// </summary>
    public static class DataConvert
    {
        /// <summary>大小端互换；返回新数组，不改入参</summary>
        public static byte[] ReverseBytes(byte[] data)
        {
            if (data == null)
            {
                throw new ArgumentNullException("data");
            }
            byte[] copy = new byte[data.Length];
            Array.Copy(data, copy, data.Length);
            Array.Reverse(copy);
            return copy;
        }

        /// <summary>两字节转 16 位整数，按指定字节序；手工组合避免依赖主机字节序</summary>
        public static short ToInt16(byte[] data, bool littleEndian)
        {
            if (data == null)
            {
                throw new ArgumentNullException("data");
            }
            if (data.Length < 2)
            {
                throw new ArgumentException("data 至少需要 2 字节", "data");
            }
            int b0 = data[0];
            int b1 = data[1];
            int value = littleEndian ? (b0 | (b1 << 8)) : ((b0 << 8) | b1);
            return unchecked((short)value);
        }

        /// <summary>四字节转单精度浮点，按指定字节序</summary>
        public static float ToSingle(byte[] data, bool littleEndian)
        {
            if (data == null)
            {
                throw new ArgumentNullException("data");
            }
            if (data.Length < 4)
            {
                throw new ArgumentException("data 至少需要 4 字节", "data");
            }
            byte[] four = new byte[4];
            Array.Copy(data, four, 4);
            if (BitConverter.IsLittleEndian != littleEndian)
            {
                Array.Reverse(four);
            }
            return BitConverter.ToSingle(four, 0);
        }

        /// <summary>取位；index 从 0 开始，返回 0 或 1</summary>
        public static int GetBit(int value, int index)
        {
            CheckBitIndex(index);
            return (value >> index) & 1;
        }

        /// <summary>置位 / 复位；返回新值，不改入参</summary>
        public static int SetBit(int value, int index, bool on)
        {
            CheckBitIndex(index);
            int mask = 1 << index;
            return on ? (value | mask) : (value & ~mask);
        }

        /// <summary>线性缩放（raw * ratio + offset）；ratio / offset 由配置提供，不写死</summary>
        public static double Scale(double raw, double ratio, double offset)
        {
            return raw * ratio + offset;
        }

        /// <summary>和校验（低 8 位累加）；LRC / CRC 属具体协议，可选不做（第 6 节「不写具体协议」）</summary>
        public static byte SumChecksum(byte[] data)
        {
            if (data == null)
            {
                throw new ArgumentNullException("data");
            }
            int sum = 0;
            for (int i = 0; i < data.Length; i++)
            {
                sum += data[i];
            }
            return unchecked((byte)(sum & 0xFF));
        }

        private static void CheckBitIndex(int index)
        {
            if (index < 0 || index > 31)
            {
                throw new ArgumentOutOfRangeException("index", "位索引需在 0–31");
            }
        }
    }
}
