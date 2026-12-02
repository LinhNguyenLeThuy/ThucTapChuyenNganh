using PagedList;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Web;
namespace TMDT.Models
{
    public class HomeViewModel
    {
        public List<CT_KHUYEN_MAI> KhuyenMais { get; set; }
        public List<DANH_MUC> DanhMucs { get; set; }
        public IPagedList<SanPhamHienThi> SanPhams { get; set; }
    }
    public class SanPhamHienThi
    {
        public string Ma_San_Pham { get; set; }
        public string Ma_Danh_Muc { get; set; }
        public string Ten_San_Pham { get; set; }
        public string Ten_Hang_SX { get; set; }
        public string Anh_Dai_Dien { get; set; }
        public string Mo_Ta { get; set; }
        public decimal Gia_Goc { get; set; }
        public decimal Gia_Ban_Thuc_Te { get; set; }
        public string Nhan_Khuyen_Mai { get; set; } // Chứa "-21%" hoặc "Khuyến mãi"
        public int So_Luong_Kho { get; set; }
    }
    public class SanPhamChiTietViewModel
    {
        public bool IsCombo { get; set; } = false; // Phân biệt Combo hay Sản phẩm lẻ
        public ComboKhuyenMaiItem ComboDetail { get; set; }
        public SAN_PHAM SanPham { get; set; }
        public List<HINH_ANH> DanhSachHinhAnh { get; set; }
        public List<BIEN_THE_SP> DanhSachBienThe { get; set; }
        public BIEN_THE_SP BienTheMacDinh { get; set; }

        // Dữ liệu khuyến mãi của biến thể mặc định
        public decimal GiaGocMacDinh { get; set; }
        public decimal GiaBanThucTeMacDinh { get; set; }
        public string NhanKhuyenMai { get; set; }
        public decimal MucGiamGia { get; set; }
        public string DonViKhuyenMai { get; set; } // "%" hoặc "Đồng"

        public List<SanPhamHienThi> SanPhamLienQuan { get; set; }
    }
    public class CTKM
    {
        public string MaCTKM { get; set; }
        public string TenCTKM { get; set; }
        public string NoiDung { get; set; }
        public string DieuKhoan { get; set; }
        public string AnhBanner { get; set; }
        public DateTime NgayBD { get; set; }
        public DateTime NgayKT { get; set; }
        public List<SanPhamHienThi> SanPhamKhuyenMai { get; set; }
        public List<ComboKhuyenMaiItem> ComboKhuyenMai { get; set; } = new List<ComboKhuyenMaiItem>();
    }
    public class BienTheKM
    {
        public decimal MucGiam { get; set; }
        public string DonVi { get; set; }
    }
    public class SoSanhViewModel
    {
        public SanPhamHienThi SanPham1 { get; set; }
        public SanPhamHienThi SanPham2 { get; set; }

        // Danh sách tất cả thông số kỹ thuật để vẽ bảng so sánh dòng-theo-dòng (nếu có)
        // Ví dụ: RAM, Bộ nhớ trong, Dung lượng pin, Chipset...
        public List<CHI_TIET_THONG_SO> ThongSoKyThuat1 { get; set; }
        public List<CHI_TIET_THONG_SO> ThongSoKyThuat2 { get; set; }
    }
    public class KhachHangViewModel
    {
        public string Ma_Khach_Hang { get; set; }

        [Display(Name = "Họ và Tên")]
        [Required(ErrorMessage = "Vui lòng nhập họ và tên")]
        [StringLength(100, ErrorMessage = "Họ tên không vượt quá 100 ký tự")]
        public string Ho_Va_Ten { get; set; }

        [Display(Name = "Số điện thoại")]
        [Required(ErrorMessage = "Vui lòng nhập số điện thoại")]
        [Phone(ErrorMessage = "Số điện thoại không hợp lệ")]
        public string So_Dien_Thoai { get; set; }

        [Display(Name = "Email")]
        [Required(ErrorMessage = "Vui lòng nhập Email")]
        [EmailAddress(ErrorMessage = "Địa chỉ Email không hợp lệ")]
        public string Email { get; set; }

        [Display(Name = "Địa chỉ")]
        public string Dia_Chi { get; set; }
    }
}