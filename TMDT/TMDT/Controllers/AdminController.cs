using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using TMDT.Attribute;
using TMDT.Models;

namespace TMDT.Controllers
{
    public class AdminController : AdminBaseController
    {
        private WebTMDTEntities1 db = new WebTMDTEntities1(); // Khởi tạo DB Context của bạn
        public ActionResult Dashboard()
        {
            // 1. Lấy thông tin Nhóm Quyền của Admin đang đăng nhập từ Session
            string adminId = Session["AdminId"]?.ToString();

            if (string.IsNullOrEmpty(adminId))
            {
                return RedirectToAction("Login", "Account");
            }

            // 2. Truy vấn lấy danh sách Mã Nhóm Quyền của Admin 
            var admin = db.QUAN_TRI.FirstOrDefault(q => q.Ma_Quan_Tri == adminId);
            if (admin == null)
            {
                return HttpNotFound();
            }

            // Lấy các nhóm quyền của admin
            var nhomQuyens = admin.NHOM_QUYEN.Select(n => n.Ma_Nhom_Quyen).ToList();

            // 3. ĐIỀU HƯỚNG THEO NHÓM QUYỀN 
            if (nhomQuyens.Contains("NQ0003")) // bộ phận vận chuyển
            {
                return RedirectToAction("VanChuyenDB", new { id = adminId });
            }

            if (nhomQuyens.Contains("NQ0002")) // bộ phận quản lý đơn hàng
            {
                return RedirectToAction("BanHangDB");
            }

            // Mặc định hoặc nếu là Super Admin -> Về Dashboard Tổng quan Quản trị
            return RedirectToAction("HeThongDB");
        }

        public ActionResult HeThongDB()
        {
            ViewBag.TongDonHang = db.DON_HANG.Count();
            ViewBag.TongSanPham = db.SAN_PHAM.Count();
            ViewBag.TongKhachHang = db.KHACH_HANG.Count();

            ViewBag.TongDoanhThu = db.CHI_TIET_DON_HANG
                .Where(ct => ct.DON_HANG.Ma_TTDH == "TTDH04")
                .Sum(ct => (decimal?)(ct.So_Luong_Mua * ct.Gia_Mua)) ?? 0;
            ViewBag.KhachHangDaMua = db.DON_HANG
        .Where(d => d.Ma_TTDH == "TTDH04")
        .Select(d => d.Ma_Khach_Hang)
        .Distinct()
        .Count();

            var topKhachHang = db.DON_HANG
       .Where(d => d.Ma_TTDH == "TTDH04")
       .GroupBy(d => new
       {
           MaKH = d.Ma_Khach_Hang,
           // Nếu KHACH_HANG null thì lấy Ten_Nguoi_Nhan từ DON_HANG
           TenKH = d.KHACH_HANG != null ? d.KHACH_HANG.Ho_Va_Ten : d.Ten_Nguoi_Nhan,
           SDT = d.KHACH_HANG != null ? d.KHACH_HANG.So_Dien_Thoai : d.SDT_Nhan
       })
       .Select(g => new TopKhachHangViewModel
       {
           MaKH = g.Key.MaKH ?? "KH_VANG_LAI",
           TenKH = string.IsNullOrEmpty(g.Key.TenKH) ? "Khách vãng lai" : g.Key.TenKH,
           SDT = string.IsNullOrEmpty(g.Key.SDT) ? "Chưa cập nhật" : g.Key.SDT,
           SoDonHoanTat = g.Count(),
           TongTienChi = g.Sum(d => d.CHI_TIET_DON_HANG.Sum(ct => (decimal?)(ct.So_Luong_Mua * ct.Gia_Mua)) ?? 0)
       })
       .OrderByDescending(x => x.TongTienChi)
       .Take(3)
       .ToList();
            ViewBag.TopKhachHang = topKhachHang;
            var donHangMoi = db.DON_HANG
                .OrderByDescending(d => d.Ngay_Dat)
                .Take(5)
                .ToList();

            ViewBag.DanhMucTrangThai = db.TRANG_THAI_DH.ToDictionary(x => x.Ma_TTDH, x => x.Ten_TTDH);

            return View("HeThongDB", donHangMoi);
        }
        public ActionResult BanHangDB()
        {
            ViewBag.DonHangChoDuyet = db.DON_HANG.Count(d => d.Ma_TTDH == "TTDH01");
            var danhSachDonChoDUyet = db.DON_HANG.Where(d=>d.Ma_TTDH == "TTDH01").OrderByDescending(d => d.Ngay_Dat).Take(5).ToList();
            return View("BanHangDB", danhSachDonChoDUyet);
        }
        public ActionResult VanChuyenDB(string id)
        {
            ViewBag.DonHangChoLay = db.DON_HANG.Count(d => d.Ma_TTDH == "TTDH02");
            ViewBag.DonHangDangGiao = db.DON_HANG.Count(d => d.Ma_TTDH == "TTDH03");
            DateTime today = DateTime.Today;
            DateTime tomorrow = today.AddDays(1);
            var lsdh = db.LICH_SU_DON_HANG.Where(ls => ls.Ma_TTDH == "TTDH04"
                                                    && ls.Thoi_Gian >= today
                                                    && ls.Thoi_Gian < tomorrow
                                                    && ls.Ma_Quan_Tri == id);
            ViewBag.GiaoThanhCongHomNay = lsdh.Count();
            var donHangGiaoHang = db.DON_HANG
                .Where(d => d.Ma_TTDH == "TTDH02" || d.Ma_TTDH == "TTDH03")
                .OrderByDescending(d => d.Ngay_Dat)
                .Take(5)
                .ToList();
            ViewBag.TrangThai = db.TRANG_THAI_DH.ToDictionary(x => x.Ma_TTDH, x => x.Ten_TTDH);
            return View("VanChuyenDB", donHangGiaoHang);
        }
        public ActionResult GioiThieu()
        {
            ViewBag.Title = "Giới Thiệu Hệ Thống";
            return View();
        }
        [HasPermission("THEM_SP")]
        [HasPermission("CHINH_SUA_SAN_PHAM")]
        [HasPermission("XOA_SP")]
        public ActionResult QuanLyDanhMucTong()
        {
            return View();
        }
    }
    public class TopKhachHangViewModel
    {
        public string MaKH { get; set; }
        public string TenKH { get; set; }
        public string SDT { get; set; }
        public int SoDonHoanTat { get; set; }
        public decimal TongTienChi { get; set; }
    }
}