using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Web;

namespace TMDT.Models
{
    public class DatHangViewModel
    {
        [Required(ErrorMessage = "Vui lòng nhập họ tên người nhận")]
        public string HoTenNhan { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập số điện thoại")]
        [Phone(ErrorMessage = "Số điện thoại không hợp lệ")]
        public string SDTNhan { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập địa chỉ giao hàng")]
        public string DiaChiNhan { get; set; }

        public string GhiChu { get; set; }

        // Nhận Mã_PTTT từ Database: 'PTTT01' (COD) hoặc 'PTTT02' (Chuyển khoản)
        [Required(ErrorMessage = "Vui lòng chọn phương thức thanh toán")]
        public string MaPTTT { get; set; } = "PTTT01";

        // Danh sách các sản phẩm chọn mua
        public List<GioHangItemViewModel> SelectedItems { get; set; } = new List<GioHangItemViewModel>();

        // Tính toán tổng tiền
        public decimal TongTienGoc => SelectedItems?.Sum(x => x.GiaGoc * x.SoLuongChon) ?? 0;
        public decimal TongThanhToan => SelectedItems?.Sum(x => x.ThanhTien) ?? 0;
        public decimal TongKhuyenMai => TongTienGoc - TongThanhToan;
    }
}