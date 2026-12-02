using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace TMDT.Models
{
    public class GioHangItemViewModel
    {
        public string LoaiDoiTuong { get; set; } // "BIEN_THE" hoặc "COMBO"
        public string MaDoiTuong { get; set; }
        public string MaSanPham { get; set; }
        public string TenSanPham { get; set; }
        public string MauSac { get; set; }
        public string DungLuong { get; set; }
        public string HinhAnh { get; set; }
        public decimal GiaGoc { get; set; }
        public decimal GiaBanThucTe { get; set; } // Giá sau khi áp dụng khuyến mãi 
        public int SoLuongChon { get; set; }
        public int SoLuongKho { get; set; }
        public decimal ThanhTien => GiaBanThucTe * SoLuongChon;

        // Danh sách biến thể cùng sản phẩm (Dành cho việc đổi phân loại nhanh của Biến thể)
        public List<BIEN_THE_SP> DanhSachBienTheCungSP { get; set; } = new List<BIEN_THE_SP>();

        //Danh sách các biến thể nếu item là COMBO
        public List<ComboThanhPhanItem> DanhSachThanhPhanCombo { get; set; } = new List<ComboThanhPhanItem>();
    }

    public class GioHangViewModel
    {
        public List<GioHangItemViewModel> Items { get; set; } = new List<GioHangItemViewModel>();
        public decimal TongTien => Items.Sum(x => x.ThanhTien);
        public int TongSoLuong => Items.Sum(x => x.SoLuongChon);
    }
}