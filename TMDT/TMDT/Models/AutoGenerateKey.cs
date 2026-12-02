using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace TMDT.Models
{
    public class AutoGenerateKey
    {
        /// <summary>
        /// Hàm sinh mã tự động tăng
        /// </summary>
        /// <param name="lastCode">Mã lớn nhất hiện tại lấy từ DB (vd: "DM0004")</param>
        /// <param name="prefix">Tiền tố chữ (vd: "DM")</param>
        /// <param name="maxLength">Tổng độ dài của mã (vd: 6 cho DM0001, 10 cho DH00000001)</param>
        public static string CreateNextCode(string lastCode, string prefix, int maxLength)
        {
            // 1. Nếu chưa có bản ghi nào trong DB, trả về mã đầu tiên
            if (string.IsNullOrEmpty(lastCode))
            {
                int numberLength = maxLength - prefix.Length;
                return prefix + 1.ToString().PadLeft(numberLength, '0'); // vd: DM + 0001 = DM0001
            }

            // 2. Tách phần số ra khỏi phần chữ tiền tố
            // Lấy từ vị trí độ dài của prefix đến hết
            string numberPartStr = lastCode.Substring(prefix.Length);

            // 3. Chuyển thành kiểu số và tăng lên 1 đơn vị
            long nextNumber = long.Parse(numberPartStr) + 1;

            // 4. Định dạng lại chuỗi số với các số 0 ở trước và ghép với tiền tố
            int targetNumberLength = maxLength - prefix.Length;
            string nextCode = prefix + nextNumber.ToString().PadLeft(targetNumberLength, '0');

            return nextCode;
        }
    }
}