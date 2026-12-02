using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Linq;
using System.Net;
using System.Web;
using System.Web.Mvc;
using TMDT.Models;

namespace TMDT.Controllers
{
    public class GIO_HANGController : Controller
    {
        private WebTMDTEntities1 db = new WebTMDTEntities1();

        // Lấy Ma_Khach_Hang từ Session đăng nhập (Nếu có)
        private string CurrentMaKhachHang => Session["KhachHang"]?.ToString();

        // 1. Hàm hỗ trợ lấy giỏ hàng từ Session (Dành cho Khách vãng lai)
        private List<GioHangItemViewModel> GetSessionGioHang()
        {
            var gioHang = Session["GioHangSession"] as List<GioHangItemViewModel>;
            if (gioHang == null)
            {
                gioHang = new List<GioHangItemViewModel>();
                Session["GioHangSession"] = gioHang;
            }
            return gioHang;
        }

        // 2. Lấy toàn bộ dữ liệu Giỏ hàng (Tự động phân loại Biến thể hoặc Combo)
        private GioHangViewModel GetGioHangData()
        {
            var gioHangViewModel = new GioHangViewModel();

            if (!string.IsNullOrEmpty(CurrentMaKhachHang))
            {
                // KHÁCH ĐÃ ĐĂNG NHẬP: Lấy từ CSDL (Bảng GIO_HANG)
                var dbGioHangItems = db.GIO_HANG.Where(g => g.Ma_Khach_Hang == CurrentMaKhachHang).ToList();

                foreach (var item in dbGioHangItems)
                {
                    string loai = string.IsNullOrEmpty(item.Loai_Doi_Tuong) ? "BIEN_THE" : item.Loai_Doi_Tuong;

                    if (loai == "BIEN_THE")
                    {
                        var bienThe = db.BIEN_THE_SP.Find(item.Ma_Doi_Tuong);
                        if (bienThe != null)
                        {
                            var sp = bienThe.SAN_PHAM;
                            var hinhAnh = db.HINH_ANH.FirstOrDefault(h => h.Ma_San_Pham == sp.Ma_San_Pham)?.Duong_Dan_HA ?? "no-image.jpg";
                            decimal giaThucTe = CalculateRealPrice(bienThe.Ma_Bien_The, "BIEN_THE", bienThe.Gia_Goc);
                            // Nạp danh sách biến thể cùng sản phẩm để chuyển đổi nhanh trên giao diện
                            var danhSachBienTheCungSP = db.BIEN_THE_SP.Where(b => b.Ma_San_Pham == sp.Ma_San_Pham).ToList();

                            gioHangViewModel.Items.Add(new GioHangItemViewModel
                            {
                                LoaiDoiTuong = "BIEN_THE",
                                MaDoiTuong = bienThe.Ma_Bien_The,
                                MaSanPham = sp.Ma_San_Pham,
                                TenSanPham = sp.Ten_San_Pham,
                                MauSac = bienThe.MAU_SAC != null ? bienThe.MAU_SAC.Ten_Mau : "",
                                DungLuong = bienThe.DUNGLUONG != null ? bienThe.DUNGLUONG.Dung_Luong : "",
                                HinhAnh = hinhAnh,
                                GiaGoc = bienThe.Gia_Goc,
                                GiaBanThucTe = giaThucTe,
                                SoLuongChon = item.So_Luong_Chon,
                                SoLuongKho = bienThe.So_Luong_Kho,
                                DanhSachBienTheCungSP = danhSachBienTheCungSP
                            });
                        }
                    }
                    else if (loai == "COMBO")
                    {
                        var combo = db.COMBO.Find(item.Ma_Doi_Tuong);
                        if (combo != null)
                        {
                            decimal giaThucTe = CalculateRealPrice(combo.Ma_Com_Bo, "COMBO", combo.Gia_Ban);
                            int khoThucTe = CalculateComboStock(combo.Ma_Com_Bo);
                            var danhSachThanhPhan = combo.CHI_TIET_COMBO.Select(ct => new ComboThanhPhanItem
                            {
                                MaSanPham = ct.BIEN_THE_SP?.SAN_PHAM?.Ma_San_Pham,
                                TenSanPham = ct.BIEN_THE_SP?.SAN_PHAM?.Ten_San_Pham ?? ct.Ma_Bien_The,
                                TenBienThe = ((ct.BIEN_THE_SP?.MAU_SAC?.Ten_Mau == "None" ? "" : ct.BIEN_THE_SP?.MAU_SAC?.Ten_Mau) + " " + (ct.BIEN_THE_SP?.DUNGLUONG?.Dung_Luong == "None" ? "" : ct.BIEN_THE_SP?.DUNGLUONG?.Dung_Luong)).Trim(),
                                SoLuong = ct.So_Luong
                            }).ToList();
                            gioHangViewModel.Items.Add(new GioHangItemViewModel
                            {
                                MaDoiTuong = combo.Ma_Com_Bo,
                                LoaiDoiTuong = "COMBO",
                                MaSanPham = combo.Ma_Com_Bo,
                                TenSanPham = "[COMBO] " + combo.Ten_Com_Bo,
                                HinhAnh = string.IsNullOrEmpty(combo.Hinh_Anh) ? "no-image.jpg" : combo.Hinh_Anh,
                                GiaGoc = combo.Gia_Ban,
                                GiaBanThucTe = giaThucTe,
                                SoLuongChon = item.So_Luong_Chon,
                                SoLuongKho = khoThucTe,
                                DanhSachThanhPhanCombo = danhSachThanhPhan
                            });
                        }
                    }
                }
            }
            else
            {
                // KHÁCH VÃNG LAI: Lấy từ Session
                var sessionItems = GetSessionGioHang();
                foreach (var item in sessionItems)
                {
                    if (item.LoaiDoiTuong == "BIEN_THE")
                    {
                        item.DanhSachBienTheCungSP = db.BIEN_THE_SP
                            .Where(b => b.Ma_San_Pham == item.MaSanPham)
                            .ToList();
                    }
                    else if (item.LoaiDoiTuong == "COMBO")
                    {
                        var combo = db.COMBO
                                      .Include("CHI_TIET_COMBO.BIEN_THE_SP.SAN_PHAM")
                                      .Include("CHI_TIET_COMBO.BIEN_THE_SP.MAU_SAC")
                                      .Include("CHI_TIET_COMBO.BIEN_THE_SP.DUNGLUONG")
                                      .FirstOrDefault(c => c.Ma_Com_Bo == item.MaDoiTuong);

                        if (combo != null)
                        {
                            item.DanhSachThanhPhanCombo = combo.CHI_TIET_COMBO.Select(ct => new ComboThanhPhanItem
                            {
                                MaSanPham = ct.BIEN_THE_SP?.SAN_PHAM?.Ma_San_Pham,
                                TenSanPham = ct.BIEN_THE_SP?.SAN_PHAM?.Ten_San_Pham ?? ct.Ma_Bien_The,
                                TenBienThe = ((ct.BIEN_THE_SP?.MAU_SAC?.Ten_Mau == "None" ? "" : ct.BIEN_THE_SP?.MAU_SAC?.Ten_Mau) + " " + (ct.BIEN_THE_SP?.DUNGLUONG?.Dung_Luong == "None" ? "" : ct.BIEN_THE_SP?.DUNGLUONG?.Dung_Luong)).Trim(),
                                SoLuong = ct.So_Luong
                            }).ToList();

                            // Cập nhật lại số lượng tồn kho thực tế của Combo tại thời điểm xem
                            item.SoLuongKho = CalculateComboStock(combo.Ma_Com_Bo);
                            item.GiaBanThucTe = CalculateRealPrice(combo.Ma_Com_Bo, "COMBO", combo.Gia_Ban);
                        }
                    }
                }

                gioHangViewModel.Items = sessionItems;
            }

            return gioHangViewModel;
        }

        // 3. Trang hiển thị Giỏ hàng
        public ActionResult Index()
        {
            var gioHang = GetGioHangData();
            return View(gioHang);
        }

        // 4. Thêm sản phẩm / Combo vào giỏ hàng
        [HttpPost]
        public ActionResult AddToGioHang(string maDoiTuong, string loaiDoiTuong = "BIEN_THE", int soLuong = 1, string actionType = "add")
        {
            int soLuongKhoMax = 999;

            if (loaiDoiTuong == "BIEN_THE")
            {
                var bienThe = db.BIEN_THE_SP.Find(maDoiTuong);
                if (bienThe == null) return HttpNotFound();
                soLuongKhoMax = bienThe.So_Luong_Kho;

                if (soLuong > soLuongKhoMax)
                {
                    TempData["ErrorMessage"] = "Số lượng tồn kho không đủ cung cấp!";
                    return RedirectToAction("Index");
                }
            }
            else if (loaiDoiTuong == "COMBO")
            {
                var combo = db.COMBO.Find(maDoiTuong);
                if (combo == null) return HttpNotFound();
                soLuongKhoMax = CalculateComboStock(maDoiTuong);
            }
            if (soLuong > soLuongKhoMax)
            {
                TempData["ErrorMessage"] = $"Số lượng kho Combo không đủ! Chỉ còn tối đa {soLuongKhoMax} gói.";
                return RedirectToAction("Index");
            }
            if (!string.IsNullOrEmpty(CurrentMaKhachHang))
            {
                var itemInDb = db.GIO_HANG.FirstOrDefault(g => g.Ma_Khach_Hang == CurrentMaKhachHang
                                                            && g.Ma_Doi_Tuong == maDoiTuong
                                                            && g.Loai_Doi_Tuong == loaiDoiTuong);
                if (itemInDb != null)
                {
                    itemInDb.So_Luong_Chon = Math.Min(itemInDb.So_Luong_Chon + soLuong, soLuongKhoMax);
                }
                else
                {
                    db.GIO_HANG.Add(new GIO_HANG
                    {
                        Ma_Khach_Hang = CurrentMaKhachHang,
                        Ma_Doi_Tuong = maDoiTuong,
                        Loai_Doi_Tuong = loaiDoiTuong,
                        So_Luong_Chon = soLuong
                    });
                }
                db.SaveChanges();
            }
            else
            {
                var sessionGioHang = GetSessionGioHang();
                var itemInSession = sessionGioHang.FirstOrDefault(x => x.MaDoiTuong == maDoiTuong && x.LoaiDoiTuong == loaiDoiTuong);

                if (itemInSession != null)
                {
                    itemInSession.SoLuongChon = Math.Min(itemInSession.SoLuongChon + soLuong, soLuongKhoMax);
                }
                else
                {
                    if (loaiDoiTuong == "BIEN_THE")
                    {
                        var bienThe = db.BIEN_THE_SP.Find(maDoiTuong);
                        var sp = bienThe.SAN_PHAM;
                        var hinhAnh = db.HINH_ANH.FirstOrDefault(h => h.Ma_San_Pham == sp.Ma_San_Pham)?.Duong_Dan_HA ?? "no-image.jpg";
                        decimal giaThucTe = CalculateRealPrice(bienThe.Ma_Bien_The, "BIEN_THE", bienThe.Gia_Goc);

                        sessionGioHang.Add(new GioHangItemViewModel
                        {
                            MaDoiTuong = bienThe.Ma_Bien_The,
                            LoaiDoiTuong = "BIEN_THE",
                            MaSanPham = sp.Ma_San_Pham,
                            TenSanPham = sp.Ten_San_Pham,
                            MauSac = bienThe.MAU_SAC != null ? bienThe.MAU_SAC.Ten_Mau : "",
                            DungLuong = bienThe.DUNGLUONG != null ? bienThe.DUNGLUONG.Dung_Luong : "",
                            HinhAnh = hinhAnh,
                            GiaGoc = bienThe.Gia_Goc,
                            GiaBanThucTe = giaThucTe,
                            SoLuongChon = soLuong,
                            SoLuongKho = bienThe.So_Luong_Kho,
                            DanhSachBienTheCungSP = db.BIEN_THE_SP.Where(b => b.Ma_San_Pham == sp.Ma_San_Pham).ToList()
                        });
                    }
                    else if (loaiDoiTuong == "COMBO")
                    {
                        var combo = db.COMBO
                  .Include("CHI_TIET_COMBO.BIEN_THE_SP.SAN_PHAM")
                  .Include("CHI_TIET_COMBO.BIEN_THE_SP.MAU_SAC")
                  .Include("CHI_TIET_COMBO.BIEN_THE_SP.DUNGLUONG")
                  .FirstOrDefault(c => c.Ma_Com_Bo == maDoiTuong);

                        if (combo != null)
                        {
                            decimal giaThucTe = CalculateRealPrice(combo.Ma_Com_Bo, "COMBO", combo.Gia_Ban);
                            int khoThucTe = CalculateComboStock(combo.Ma_Com_Bo);

                            var danhSachThanhPhan = combo.CHI_TIET_COMBO.Select(ct => new ComboThanhPhanItem
                            {
                                MaSanPham = ct.BIEN_THE_SP?.SAN_PHAM?.Ma_San_Pham,
                                TenSanPham = ct.BIEN_THE_SP?.SAN_PHAM?.Ten_San_Pham ?? ct.Ma_Bien_The,
                                TenBienThe = ((ct.BIEN_THE_SP?.MAU_SAC?.Ten_Mau ?? "") + " " + (ct.BIEN_THE_SP?.DUNGLUONG?.Dung_Luong ?? "")).Trim(),
                                SoLuong = ct.So_Luong
                            }).ToList();

                            sessionGioHang.Add(new GioHangItemViewModel
                            {
                                MaDoiTuong = combo.Ma_Com_Bo,
                                LoaiDoiTuong = "COMBO",
                                MaSanPham = combo.Ma_Com_Bo,
                                TenSanPham = "[COMBO] " + combo.Ten_Com_Bo,
                                MauSac = "Combo",
                                DungLuong = "Chuẩn",
                                HinhAnh = string.IsNullOrEmpty(combo.Hinh_Anh) ? "no-image.jpg" : combo.Hinh_Anh,
                                GiaGoc = combo.Gia_Ban,
                                GiaBanThucTe = giaThucTe,
                                SoLuongChon = soLuong,
                                SoLuongKho = khoThucTe,
                                DanhSachThanhPhanCombo = danhSachThanhPhan, 
                                DanhSachBienTheCungSP = new List<BIEN_THE_SP>()
                            });
                        }
                    }
                }
            }

            if (actionType == "buyNow")
            {
                return RedirectToAction("DatHang", "DatHang");
            }

            TempData["SuccessMessage"] = "Đã thêm sản phẩm vào giỏ hàng!";
            return RedirectToAction("Index");
        }

        // 5. Cập nhật số lượng qua Ajax
        [HttpPost]
        public JsonResult UpdateQuantity(string maDoiTuong, string loaiDoiTuong, int newQuantity)
        {
            if (newQuantity < 1)
                return Json(new { success = false, message = "Dữ liệu không hợp lệ!" });

            int soLuongKhoMax=99999;
            decimal giaThucTe = 0;

            if (loaiDoiTuong == "BIEN_THE")
            {
                var bienThe = db.BIEN_THE_SP.Find(maDoiTuong);
                if (bienThe == null) return Json(new { success = false, message = "Sản phẩm không tồn tại!" });

                soLuongKhoMax = bienThe.So_Luong_Kho;
                if (newQuantity > soLuongKhoMax)
                {
                    return Json(new { success = false, message = "Số lượng kho không đủ!", maxKho = soLuongKhoMax });
                }

                giaThucTe = CalculateRealPrice(bienThe.Ma_Bien_The, "BIEN_THE", bienThe.Gia_Goc);
            }
            else if (loaiDoiTuong == "COMBO")
            {
                var combo = db.COMBO.Find(maDoiTuong);
                if (combo == null) return Json(new { success = false, message = "Combo không tồn tại!" });
                soLuongKhoMax = CalculateComboStock(maDoiTuong);
                if (newQuantity > soLuongKhoMax)
                {
                    return Json(new { success = false, message = $"Số lượng kho Combo chỉ còn tối đa {soLuongKhoMax} gói!", maxKho = soLuongKhoMax });
                }
                giaThucTe = CalculateRealPrice(combo.Ma_Com_Bo, "COMBO", combo.Gia_Ban);
            }

            decimal itemThanhTien = giaThucTe * newQuantity;

            if (!string.IsNullOrEmpty(CurrentMaKhachHang))
            {
                var itemInDb = db.GIO_HANG.FirstOrDefault(g => g.Ma_Khach_Hang == CurrentMaKhachHang
                                                            && g.Ma_Doi_Tuong == maDoiTuong
                                                            && g.Loai_Doi_Tuong == loaiDoiTuong);
                if (itemInDb != null)
                {
                    itemInDb.So_Luong_Chon = Math.Min(newQuantity, soLuongKhoMax);
                    db.SaveChanges();
                }
            }
            else
            {
                var sessionGioHang = GetSessionGioHang();
                var itemInSession = sessionGioHang.FirstOrDefault(x => x.MaDoiTuong == maDoiTuong && x.LoaiDoiTuong == loaiDoiTuong);
                if (itemInSession != null)
                {
                    itemInSession.SoLuongChon = newQuantity;
                    itemThanhTien = itemInSession.ThanhTien;
                }
            }

            var fullGioHang = GetGioHangData();
            return Json(new
            {
                success = true,
                itemThanhTien = itemThanhTien.ToString("N0") + " đ",
                tongTien = fullGioHang.TongTien.ToString("N0") + " đ",
                tongSoLuong = fullGioHang.TongSoLuong
            });
        }

        // 6. Xóa khỏi giỏ hàng
        [HttpPost]
        public JsonResult RemoveItem(string maDoiTuong, string loaiDoiTuong = "BIEN_THE")
        {
            if (!string.IsNullOrEmpty(CurrentMaKhachHang))
            {
                var itemInDb = db.GIO_HANG.FirstOrDefault(g => g.Ma_Khach_Hang == CurrentMaKhachHang
                                                            && g.Ma_Doi_Tuong == maDoiTuong
                                                            && g.Loai_Doi_Tuong == loaiDoiTuong);
                if (itemInDb != null)
                {
                    db.GIO_HANG.Remove(itemInDb);
                    db.SaveChanges();
                }
            }
            else
            {
                var sessionGioHang = GetSessionGioHang();
                sessionGioHang.RemoveAll(x => x.MaDoiTuong == maDoiTuong && x.LoaiDoiTuong == loaiDoiTuong);
            }

            var fullGioHang = GetGioHangData();
            return Json(new
            {
                success = true,
                tongTien = fullGioHang.TongTien.ToString("N0") + " đ",
                tongSoLuong = fullGioHang.TongSoLuong,
                isEmpty = !fullGioHang.Items.Any()
            });
        }

        // 7. Tính giá thực tế áp dụng Khuyến mãi (Polymorphic)
        private decimal CalculateRealPrice(string maDoiTuong, string loaiDoiTuong, decimal giaGoc)
        {
            var now = DateTime.Now;

            var km = (from ctksp in db.CTKM_SAN_PHAM
                      join ctkm in db.CT_KHUYEN_MAI on ctksp.Ma_CTKM equals ctkm.Ma_CTKM
                      where ctksp.Ma_Doi_Tuong == maDoiTuong
                         && ctksp.Loai_Doi_Tuong == loaiDoiTuong
                         && ctkm.Ngay_Bat_Dau_CT <= now
                         && ctkm.Ngay_Ket_Thuc_CT >= now
                      select ctksp).FirstOrDefault();

            if (km != null)
            {
                if (km.Don_Vi == "%")
                {
                    return giaGoc - (giaGoc * (km.Muc_Giam_Gia / 100m));
                }
                else if (km.Don_Vi == "VND" || km.Don_Vi == "Đồng")
                {
                    return Math.Max(0, giaGoc - km.Muc_Giam_Gia);
                }
            }
            return giaGoc;
        }

        // 8. Thay đổi biến thể sản phẩm ngay trong giỏ hàng
        [HttpPost]
        public JsonResult ChangeVariant(string oldMaBienThe, string newMaBienThe)
        {
            var newBt = db.BIEN_THE_SP.Find(newMaBienThe);
            if (newBt == null)
                return Json(new { success = false, message = "Biến thể không tồn tại!" });

            if (!string.IsNullOrEmpty(CurrentMaKhachHang))
            {
                var oldItem = db.GIO_HANG.FirstOrDefault(g => g.Ma_Khach_Hang == CurrentMaKhachHang
                                                            && g.Ma_Doi_Tuong == oldMaBienThe
                                                            && g.Loai_Doi_Tuong == "BIEN_THE");
                if (oldItem != null)
                {
                    int qty = oldItem.So_Luong_Chon;
                    db.GIO_HANG.Remove(oldItem);

                    var newItem = db.GIO_HANG.FirstOrDefault(g => g.Ma_Khach_Hang == CurrentMaKhachHang
                                                                && g.Ma_Doi_Tuong == newMaBienThe
                                                                && g.Loai_Doi_Tuong == "BIEN_THE");
                    if (newItem != null)
                    {
                        newItem.So_Luong_Chon = Math.Min(newItem.So_Luong_Chon + qty, newBt.So_Luong_Kho);
                    }
                    else
                    {
                        db.GIO_HANG.Add(new GIO_HANG
                        {
                            Ma_Khach_Hang = CurrentMaKhachHang,
                            Ma_Doi_Tuong = newMaBienThe,
                            Loai_Doi_Tuong = "BIEN_THE",
                            So_Luong_Chon = Math.Min(qty, newBt.So_Luong_Kho)
                        });
                    }
                    db.SaveChanges();
                }
            }
            else
            {
                var sessionCart = GetSessionGioHang();
                var oldItem = sessionCart.FirstOrDefault(x => x.MaDoiTuong == oldMaBienThe && x.LoaiDoiTuong == "BIEN_THE");
                if (oldItem != null)
                {
                    int qty = oldItem.SoLuongChon;
                    sessionCart.Remove(oldItem);

                    var newItem = sessionCart.FirstOrDefault(x => x.MaDoiTuong == newMaBienThe && x.LoaiDoiTuong == "BIEN_THE");
                    if (newItem != null)
                    {
                        newItem.SoLuongChon = Math.Min(newItem.SoLuongChon + qty, newBt.So_Luong_Kho);
                    }
                    else
                    {
                        var sp = newBt.SAN_PHAM;
                        var hinhAnh = db.HINH_ANH.FirstOrDefault(h => h.Ma_San_Pham == sp.Ma_San_Pham)?.Duong_Dan_HA ?? "no-image.jpg";
                        decimal giaThucTe = CalculateRealPrice(newBt.Ma_Bien_The, "BIEN_THE", newBt.Gia_Goc);

                        sessionCart.Add(new GioHangItemViewModel
                        {
                            MaDoiTuong = newBt.Ma_Bien_The,
                            LoaiDoiTuong = "BIEN_THE",
                            MaSanPham = sp.Ma_San_Pham,
                            TenSanPham = sp.Ten_San_Pham,
                            MauSac = newBt.MAU_SAC != null ? newBt.MAU_SAC.Ten_Mau : "",
                            DungLuong = newBt.DUNGLUONG != null ? newBt.DUNGLUONG.Dung_Luong : "",
                            HinhAnh = hinhAnh,
                            GiaGoc = newBt.Gia_Goc,
                            GiaBanThucTe = giaThucTe,
                            SoLuongChon = Math.Min(qty, newBt.So_Luong_Kho),
                            SoLuongKho = newBt.So_Luong_Kho,
                            DanhSachBienTheCungSP = db.BIEN_THE_SP.Where(b => b.Ma_San_Pham == sp.Ma_San_Pham).ToList()
                        });
                    }
                }
            }

            return Json(new { success = true });
        }

        // 9. Hiển thị Badge số lượng trên Header/Layout
        [ChildActionOnly]
        public ActionResult CartCount()
        {
            int totalCount = 0;

            if (!string.IsNullOrEmpty(CurrentMaKhachHang))
            {
                totalCount = db.GIO_HANG
                               .Where(g => g.Ma_Khach_Hang == CurrentMaKhachHang)
                               .Sum(g => (int?)g.So_Luong_Chon) ?? 0;
            }
            else
            {
                var sessionGioHang = GetSessionGioHang();
                totalCount = sessionGioHang.Sum(x => x.SoLuongChon);
            }

            return PartialView("_CartCount", totalCount);
        }
        // Tính số lượng tồn kho thực tế tối đa mà Combo có thể bán
        private int CalculateComboStock(string maCombo)
        {
            var chiTiets = db.CHI_TIET_COMBO
                             .Include(c => c.BIEN_THE_SP)
                             .Where(c => c.Ma_Com_Bo == maCombo)
                             .ToList();

            if (!chiTiets.Any()) return 0;

            int maxComboPossible = int.MaxValue;

            foreach (var ct in chiTiets)
            {
                if (ct.BIEN_THE_SP == null || ct.So_Luong <= 0) return 0;

                // Số lượng combo tối đa có thể ghép từ biến thể này
                int possibleFromThisVariant = ct.BIEN_THE_SP.So_Luong_Kho / ct.So_Luong;

                if (possibleFromThisVariant < maxComboPossible)
                {
                    maxComboPossible = possibleFromThisVariant;
                }
            }

            return maxComboPossible == int.MaxValue ? 0 : maxComboPossible;
        }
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