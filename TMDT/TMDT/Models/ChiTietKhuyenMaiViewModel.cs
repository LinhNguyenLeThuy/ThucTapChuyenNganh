using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace TMDT.Models
{
    public class BienTheKhuyenMaiItem
    {
        public string Ma_Bien_The { get; set; }
        public string Ten_San_Pham { get; set; }
        public string Ten_Bien_The { get; set; } // Ví dụ: Đỏ / 128GB
        public string Hinh_Anh { get; set; }
        public decimal Gia_Goc { get; set; }
        public decimal Gia_Khuyen_Mai { get; set; }
        public double Muc_Giam { get; set; } // % giảm hoặc số tiền giảm
        public string Don_Vi { get; set; }

    }
    public class ComboThanhPhanItem
    {
        public string MaSanPham { get; set; }
        public string TenSanPham { get; set; }
        public string TenBienThe { get; set; }
        public int SoLuong { get; set; }
        public string HinhAnh { get; set; }     
        public decimal GiaGoc { get; set; }
    }


    // Item hiển thị Combo áp dụng KM
    public class ComboKhuyenMaiItem
    {
        public string Ma_Com_Bo { get; set; }
        public string Ten_Com_Bo { get; set; }
        public string Ma_Danh_Muc { get; set; }
        public string Hinh_Anh { get; set; }
        public string Mo_Ta { get; set; }
        public decimal Gia_Goc_Combo { get; set; }
        public decimal Gia_Khuyen_Mai { get; set; }
        public double Muc_Giam { get; set; }
        public string Don_Vi { get; set; }
        public List<ComboThanhPhanItem> DanhSachThanhPhan { get; set; } = new List<ComboThanhPhanItem>();
    }

    // ViewModel tổng cho View Details
    public class ChiTietKhuyenMaiViewModel
    {
        public CT_KHUYEN_MAI KhuyenMai { get; set; }
        public List<BienTheKhuyenMaiItem> DanhSachBienThe { get; set; } = new List<BienTheKhuyenMaiItem>();
        public List<ComboKhuyenMaiItem> DanhSachCombo { get; set; } = new List<ComboKhuyenMaiItem>();
    }
}