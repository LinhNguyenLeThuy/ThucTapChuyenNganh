using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Web;

namespace TMDT.Models
{
    public class QuanTriViewModal
    {
        [Required(ErrorMessage = "Mã quản trị không được để trống")]
        [StringLength(7, ErrorMessage = "Mã quản trị tối đa 7 ký tự")]
        public string Ma_Quan_Tri { get; set; }

        [Required(ErrorMessage = "Họ và tên không được để trống")]
        [StringLength(100)]
        public string Ho_Va_Ten { get; set; }

        [Required(ErrorMessage = "Số điện thoại không được để trống")]
        [StringLength(15)]
        public string So_Dien_Thoai { get; set; }

        [Required(ErrorMessage = "Email không được để trống")]
        [EmailAddress(ErrorMessage = "Email không đúng định dạng")]
        [StringLength(100)]
        public string Email { get; set; }

        [StringLength(255)]
        public string Dia_Chi { get; set; }

        [StringLength(255)]
        public string Mat_Khau { get; set; }

        // Danh sách lưu trữ các Mã Nhóm Quyền được Admin tích chọn trên giao diện
        public List<string> SelectedNhomQuyen { get; set; } = new List<string>();
    }
}