using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Web;

namespace TMDT.Models
{
    public class ChucNangViewModal
    {
        public string Ma_Chuc_Nang { get; set; }

        [Required(ErrorMessage = "Tên chức năng không được để trống")]
        [StringLength(100)]
        public string Ten_Chuc_Nang { get; set; }

        // Danh sách các Nhóm Quyền sở hữu chức năng này
        public List<NHOM_QUYEN> DanhSachNhomQuyen { get; set; } = new List<NHOM_QUYEN>();

        // Danh sách các Menu hiển thị chức năng này
        public List<MENU> DanhSachMenu { get; set; } = new List<MENU>();

        public List<string> SelectedNhomQuyen { get; set; } = new List<string>();
        public List<string> SelectedMenu { get; set; } = new List<string>();
    }
}