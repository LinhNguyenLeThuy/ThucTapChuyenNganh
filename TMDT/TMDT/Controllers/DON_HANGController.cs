using PagedList;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Linq;
using System.Net;
using System.Web;
using System.Web.Mvc;
using TMDT.Attribute;
using TMDT.Models;

namespace TMDT.Controllers
{
    public class DON_HANGController : AdminBaseController
    {
        private WebTMDTEntities1 db = new WebTMDTEntities1();

        // GET: DON_HANG
        public ActionResult Index(string searchString, string maTrangThai, int? page)
        {
            var sessionUser = Session["Admin"] as QUAN_TRI;
            var currentAdmin = db.QUAN_TRI.Include(q => q.NHOM_QUYEN)
                                         .FirstOrDefault(q => q.Ma_Quan_Tri == sessionUser.Ma_Quan_Tri);

            // Kiểm tra xem User này có chứa mã Nhóm Quyền là SHIPPER hay không
            bool isShipper = currentAdmin != null && currentAdmin.NHOM_QUYEN.Any(nq => nq.Ma_Nhom_Quyen == "NQ0003");

            // Truyền dữ liệu phân quyền ra View
            ViewBag.UserRole = isShipper ? "SHIPPER" : "ADMIN";

            var danhSachDonHang = db.DON_HANG
                                     .Include(d => d.KHACH_HANG)
                                     .Include(d => d.PHUONG_THUC_TT)
                                     .Include(d => d.TRANG_THAI_DH);

            // Xử lý Lọc dữ liệu theo Role
            if (isShipper)
            {
                string maShipper = currentAdmin.Ma_Quan_Tri;

                // Shipper chỉ nhìn thấy các đơn ở trạng thái 'TTDH02' CHƯA CÓ Shipper nào tiếp nhận (Lịch sử chưa từng xuất hiện TTDH03). Hoặc các đơn mà chính Shipper này ĐÃ/ĐANG xử lý (Có bản ghi trong Lich_Su_Don_Hang gắn với Ma_Quan_Tri của Shipper)
                danhSachDonHang = danhSachDonHang.Where(d =>
                    (d.Ma_TTDH == "TTDH02")||d.LICH_SU_DON_HANG.Any(ls => ls.Ma_Quan_Tri == maShipper)
                );
            }
            // Lọc theo chuỗi tìm kiếm
            if (!string.IsNullOrEmpty(searchString))
            {
                searchString = searchString.Trim().ToLower();
                danhSachDonHang = danhSachDonHang.Where(d => d.Ten_Nguoi_Nhan.ToLower().Contains(searchString)
                                                          || d.SDT_Nhan.Contains(searchString));
            }

            // Lọc theo trạng thái đơn hàng
            if (!string.IsNullOrEmpty(maTrangThai))
            {
                danhSachDonHang = danhSachDonHang.Where(d => d.Ma_TTDH == maTrangThai);
            }

            var danhSachSapXep = danhSachDonHang.OrderBy(d => d.Ma_TTDH)
                                                .ThenByDescending(d => d.Ngay_Dat);

            int pageSize = 5;
            int pageNumber = (page ?? 1);

            ViewBag.Ma_TTDH = new SelectList(db.TRANG_THAI_DH, "Ma_TTDH", "Ten_TTDH", maTrangThai);
            ViewBag.CurrentSearch = searchString;
            ViewBag.CurrentStatus = maTrangThai;

            return View(danhSachSapXep.ToList().ToPagedList(pageNumber, pageSize));
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        [HasPermission("CAP_NHAT_GH")]
        public ActionResult CapNhatTienDo(string id, string maTrangThaiMoi, string ghiChu)
        {
            if (string.IsNullOrEmpty(id)) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            DON_HANG donHang = db.DON_HANG.Find(id);
            if (donHang == null) return HttpNotFound();

            var currentAdmin = Session["Admin"] as QUAN_TRI;
            if (currentAdmin == null)
            {
                return RedirectToAction("Login", "Account");
            }
            string maShipper = currentAdmin.Ma_Quan_Tri;

            // Nếu người dùng không nhập ghi chú, tự động gắn ghi chú mặc định theo trạng thái mới
            if (string.IsNullOrWhiteSpace(ghiChu))
            {
                if (maTrangThaiMoi == "TTDH03") ghiChu = "Shipper nhận đơn và bắt đầu vận chuyển.";
                else if (maTrangThaiMoi == "TTDH04") ghiChu = "Giao hàng thành công.";
                else if (maTrangThaiMoi == "TTDH05") ghiChu = "Giao hàng thất bại.";
                else ghiChu = "Shipper cập nhật trạng thái vận chuyển.";
            }

            // 1. Cập nhật trạng thái mới cho Đơn hàng
            donHang.Ma_TTDH = maTrangThaiMoi;
            if (donHang.Ma_PTTT == "PTTT01" &&maTrangThaiMoi == "TTDH04")
            {
                donHang.Trang_Thai_Thanh_Toan = "DA_THANH_TOAN";
            }
            // 2. Tạo mã Lịch sử đơn hàng mới
            string lastMaLSDH = db.LICH_SU_DON_HANG
                                  .OrderByDescending(x => x.Ma_LSDH)
                                  .Select(x => x.Ma_LSDH)
                                  .FirstOrDefault();

            string newIdLS = AutoGenerateKey.CreateNextCode(lastMaLSDH, "LS", 10);

            // 3. Ghi log Nhật ký vận chuyển
            var log = new LICH_SU_DON_HANG
            {
                Ma_LSDH = newIdLS,
                Ma_Don_Hang = id,
                Ma_TTDH = maTrangThaiMoi,
                Thoi_Gian = DateTime.Now,
                Ghi_Chu = ghiChu,
                Ma_Quan_Tri = maShipper
            };

            db.LICH_SU_DON_HANG.Add(log);
            if (maTrangThaiMoi == "TTDH05")
            {
                var dsbt = db.CHI_TIET_DON_HANG.Where(ct => ct.Ma_Don_Hang == id).ToList();
                foreach (var bt in dsbt)
                {
                    var bienThe = db.BIEN_THE_SP.Find(bt.Ma_Doi_Tuong);
                    if (bienThe != null)
                    {
                        bienThe.So_Luong_Kho += bt.So_Luong_Mua;
                    }
                }
            }
            db.SaveChanges();

            return RedirectToAction("Index");
        }
        // POST: DON_HANG/DuyetDon/DH00000001
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult DuyetDon(string id)
        {
            if (string.IsNullOrEmpty(id)) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            DON_HANG donHang = db.DON_HANG.Find(id);
            if (donHang == null) return HttpNotFound();

            // 1. Cập nhật trạng thái đơn hàng sang TTDH02 (Đã duyệt / Chờ giao hàng)
            donHang.Ma_TTDH = "TTDH02";
            if(donHang.Ma_PTTT== "PTTT02")
            {
                donHang.Trang_Thai_Thanh_Toan = "DA_THANH_TOAN";
            }
            if (donHang.Ma_PTTT == "PTTT01")
            {
                donHang.Trang_Thai_Thanh_Toan = "DA_XAC_THUC";
            }

            string lastMaLSDH = db.LICH_SU_DON_HANG
                                .OrderByDescending(x => x.Ma_LSDH)
                                .Select(x => x.Ma_LSDH)
                                .FirstOrDefault();
            string newIdLS = AutoGenerateKey.CreateNextCode(lastMaLSDH, "LS", 10);

            var log = new LICH_SU_DON_HANG
            {
                Ma_LSDH = newIdLS, 
                Ma_Don_Hang = id,
                Ma_TTDH = "TTDH02",
                Thoi_Gian = DateTime.Now,
                Ghi_Chu = "Admin đã đối soát và phê duyệt đơn hàng hệ thống.",
                Ma_Quan_Tri = (Session["Admin"] as QUAN_TRI)?.Ma_Quan_Tri ?? "QT00001" // Lấy từ Session người dùng đang đăng nhập
            };

            db.LICH_SU_DON_HANG.Add(log);
            db.SaveChanges();

            return RedirectToAction("Index");
        }

        // POST: DON_HANG/TuChoiDon/DH00000001
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult TuChoiDon(string id)
        {
            if (string.IsNullOrEmpty(id)) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            DON_HANG donHang = db.DON_HANG.Find(id);
            if (donHang == null) return HttpNotFound();
            // 1. Cập nhật trạng thái đơn hàng sang TTDH05 (Đã hủy)
            donHang.Ma_TTDH = "TTDH05";

            string lastMaLSDH = db.LICH_SU_DON_HANG
                                .OrderByDescending(x => x.Ma_LSDH)
                                .Select(x => x.Ma_LSDH)
                                .FirstOrDefault();
            string newIdLS = AutoGenerateKey.CreateNextCode(lastMaLSDH, "LS", 10);
            var log = new LICH_SU_DON_HANG
            {
                Ma_LSDH = newIdLS, 
                Ma_Don_Hang = id,
                Ma_TTDH = "TTDH05",
                Thoi_Gian = DateTime.Now,
                Ghi_Chu = "Đơn hàng bị Từ Chối bởi Quản trị viên.",
                Ma_Quan_Tri = (Session["Admin"] as QUAN_TRI)?.Ma_Quan_Tri ?? "QT00001"
            };
            db.LICH_SU_DON_HANG.Add(log);
            var dsbt = db.CHI_TIET_DON_HANG.Where(ct => ct.Ma_Don_Hang == id).ToList();
            
            HoanKho(id);
            db.SaveChanges();
            return RedirectToAction("Index");
        }

        // GET: DON_HANG/Details/5
        public ActionResult Details(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }

            var sessionUser = Session["Admin"] as QUAN_TRI;
            if (sessionUser != null)
            {
                var currentAdmin = db.QUAN_TRI.Include(q => q.NHOM_QUYEN)
                                              .FirstOrDefault(q => q.Ma_Quan_Tri == sessionUser.Ma_Quan_Tri);
                bool isShipper = currentAdmin != null && currentAdmin.NHOM_QUYEN.Any(nq => nq.Ma_Nhom_Quyen == "NQ0003");
                ViewBag.UserRole = isShipper ? "SHIPPER" : "ADMIN";
            }

            DON_HANG dON_HANG = db.DON_HANG
                                  .Include(d => d.KHACH_HANG)
                                  .Include(d => d.PHUONG_THUC_TT)
                                  .Include(d => d.TRANG_THAI_DH)
                                  .Include(d => d.CHI_TIET_DON_HANG)
                                  .Include(d => d.CHI_TIET_COMBO_DONHANG) // Nạp thông tin biến thể của Combo
                                  .Include(d => d.LICH_SU_DON_HANG.Select(ls => ls.QUAN_TRI))
                                  .Include(d => d.LICH_SU_DON_HANG.Select(ls => ls.TRANG_THAI_DH))
                                  .FirstOrDefault(d => d.Ma_Don_Hang == id);

            if (dON_HANG == null)
            {
                return HttpNotFound();
            }

            // 1. Tập hợp mã các biến thể lẻ có trong đơn
            var listMaBienTheLe = dON_HANG.CHI_TIET_DON_HANG
                .Where(ct => ct.Loai_Doi_Tuong == "BIEN_THE")
                .Select(ct => ct.Ma_Doi_Tuong)
                .Distinct()
                .ToList();

            var dictBienThe = db.BIEN_THE_SP
                .Include(b => b.SAN_PHAM)
                .Include(b => b.SAN_PHAM.HINH_ANH)
                .Include(b => b.MAU_SAC)
                .Include(b => b.DUNGLUONG)
                .Where(b => listMaBienTheLe.Contains(b.Ma_Bien_The))
                .ToDictionary(b => b.Ma_Bien_The, b => b);

            // 2. Tập hợp mã các Combo có trong đơn
            var listMaCombo = dON_HANG.CHI_TIET_DON_HANG
                .Where(ct => ct.Loai_Doi_Tuong == "COMBO")
                .Select(ct => ct.Ma_Doi_Tuong)
                .Distinct()
                .ToList();

            var dictCombo = db.COMBO
                .Where(c => listMaCombo.Contains(c.Ma_Com_Bo))
                .ToDictionary(c => c.Ma_Com_Bo, c => c);

            ViewBag.DictBienThe = dictBienThe;
            ViewBag.DictCombo = dictCombo;

            // Sắp xếp lịch sử đơn hàng theo thời gian
            if (dON_HANG.LICH_SU_DON_HANG != null)
            {
                dON_HANG.LICH_SU_DON_HANG = dON_HANG.LICH_SU_DON_HANG.OrderBy(ls => ls.Thoi_Gian).ToList();
            }

            return View(dON_HANG);
        }
        #region Hàm trợ giúp Hoàn Kho (Helper Method)
        /// <summary>
        /// Hoàn kho biến thể khi đơn hàng bị từ chối / hủy
        /// </summary>
        private void HoanKho(string maDonHang)
        {
            var dsChiTiet = db.CHI_TIET_DON_HANG.Where(ct => ct.Ma_Don_Hang == maDonHang).ToList();

            foreach (var ct in dsChiTiet)
            {
                if (ct.Loai_Doi_Tuong == "BIEN_THE")
                {
                    //Hoàn kho cho Biến thể
                    var bienThe = db.BIEN_THE_SP.Find(ct.Ma_Doi_Tuong);
                    if (bienThe != null)
                    {
                        bienThe.So_Luong_Kho += ct.So_Luong_Mua;
                    }
                }
                else if (ct.Loai_Doi_Tuong == "COMBO")
                {
                    // Hoàn kho cho các biến thể trong Combo
                    var bientheCombo = db.CHI_TIET_COMBO_DONHANG
                                      .Where(cb => cb.Ma_Don_Hang == maDonHang && cb.Ma_Com_Bo == ct.Ma_Doi_Tuong)
                                      .ToList();

                    if (bientheCombo.Any())
                    {
                        foreach (var btc in bientheCombo)
                        {
                            var bienTheGoc = db.BIEN_THE_SP.Find(btc.Ma_Bien_The_Goc);
                            if (bienTheGoc != null)
                            {
                                int soLuongHoan = btc.So_Luong_Trong_Combo * ct.So_Luong_Mua;
                                bienTheGoc.So_Luong_Kho += soLuongHoan;
                            }
                        }
                    }
                    
                }
            }
        }
        #endregion
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                db.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
