using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace TMDT.Models
{
    public class NhomQuyenViewModal
    {
        public string Ma_Nhom_Quyen { get; set; }
        public string Ten_Nhom_Quyen { get; set; }
        public string Mo_Ta { get; set; }

        // Danh sách lưu mã chức năng được chọn (dạng Checkbox list)
        public List<string> SelectedChucNang { get; set; } = new List<string>();

        // Danh sách toàn bộ chức năng trong hệ thống
        public List<CHUC_NANG> ChucNang { get; set; } = new List<CHUC_NANG>();
    }
}