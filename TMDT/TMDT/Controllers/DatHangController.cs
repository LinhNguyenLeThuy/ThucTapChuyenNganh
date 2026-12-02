using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.Entity;
using System.IO;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using TMDT.Helpers;
using TMDT.Models;

namespace TMDT.Controllers
{
    public class DatHangController : Controller
    {
        private WebTMDTEntities1 db = new WebTMDTEntities1();

        // Lấy mã khách hàng nếu đã đăng nhập
        private string CurrentMaKhachHang => Session["KhachHang"]?.ToString();

        #region 1. Hiển thị Trang Đặt Hàng
        // GET: /DatHang/DatHang?items=BT01_SP00001|BIEN_THE,CB00001|COMBO
        [OutputCache(NoStore = true, Duration = 0, VaryByParam = "None")]
        public ActionResult DatHang(string items)
        {
            if (string.IsNullOrEmpty(items))
            {
                TempData["ErrorMessage"] = "Vui lòng chọn sản phẩm để thanh toán!";
                return RedirectToAction("Index", "GIO_HANG");
            }

            var arrSelectedKeys = items.Split(',').Distinct().ToList();
            var checkoutModel = new DatHangViewModel();

            // 1. ƯU TIÊN LẤY LẠI THÔNG TIN FORM KHI ĐƯỢC CHUYỂN VỀ TỪ VNPAY
            if (TempData["PrefillHoTenNhan"] != null)
            {
                checkoutModel.HoTenNhan = TempData["PrefillHoTenNhan"]?.ToString();
                checkoutModel.SDTNhan = TempData["PrefillSDTNhan"]?.ToString();
                checkoutModel.DiaChiNhan = TempData["PrefillDiaChiNhan"]?.ToString();
                checkoutModel.GhiChu = TempData["PrefillGhiChu"]?.ToString();
                checkoutModel.MaPTTT = TempData["PrefillMaPTTT"]?.ToString() ?? "PTTT03";
            }
            // 2. NẾU LẦN ĐẦU VÀO -> TỰ ĐIỀN THEO PROFILE TÀI KHOẢN
            else if (!string.IsNullOrEmpty(CurrentMaKhachHang))
            {
                var khachHang = db.KHACH_HANG.Find(CurrentMaKhachHang);
                if (khachHang != null)
                {
                    checkoutModel.HoTenNhan = khachHang.Ho_Va_Ten;
                    checkoutModel.SDTNhan = khachHang.So_Dien_Thoai;
                    checkoutModel.DiaChiNhan = khachHang.Dia_Chi;
                }
            }

            checkoutModel.SelectedItems = GetSelectedCartItems(arrSelectedKeys);

            if (!checkoutModel.SelectedItems.Any())
            {
                TempData["ErrorMessage"] = "Sản phẩm/Combo đã chọn không tồn tại hoặc đã bị xóa!";
                return RedirectToAction("Index", "GIO_HANG");
            }

            // Kiểm tra tồn kho trước khi hiển thị trang thanh toán
            foreach (var item in checkoutModel.SelectedItems)
            {
                if (item.LoaiDoiTuong == "BIEN_THE")
                {
                    var bienThe = db.BIEN_THE_SP.Find(item.MaDoiTuong);
                    if (bienThe == null || item.SoLuongChon > bienThe.So_Luong_Kho)
                    {
                        TempData["ErrorMessage"] = $"Sản phẩm '{item.TenSanPham}' không đủ số lượng trong kho!";
                        return RedirectToAction("Index", "GIO_HANG");
                    }
                }
                else if (item.LoaiDoiTuong == "COMBO")
                {
                    int khoCombo = CalculateComboStock(item.MaDoiTuong);
                    if (item.SoLuongChon > khoCombo)
                    {
                        TempData["ErrorMessage"] = $"Gói '{item.TenSanPham}' không đủ số lượng trong kho!";
                        return RedirectToAction("Index", "GIO_HANG");
                    }
                }
            }

            ViewBag.SelectedItemsParam = items;
            return View(checkoutModel);
        }
        #endregion

        #region 2. Xử lý Tạo Đơn Hàng (PlaceOrder)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult PlaceOrder(DatHangViewModel model, string selectedItemsParam, HttpPostedFileBase billImage)
        {
            var arrSelectedKeys = (selectedItemsParam ?? "").Split(',').Distinct().ToList();
            var cartItems = GetSelectedCartItems(arrSelectedKeys);

            if (!cartItems.Any())
            {
                ModelState.AddModelError("", "Không tìm thấy sản phẩm cần thanh toán.");
            }

            // Bắt buộc gửi ảnh Bill nếu chọn Chuyển khoản (PTTT02)
            if (model.MaPTTT == "PTTT02" && (billImage == null || billImage.ContentLength == 0))
            {
                ModelState.AddModelError("MaPTTT", "Vui lòng tải lên hình ảnh hóa đơn/bill chuyển khoản!");
            }

            if (!ModelState.IsValid)
            {
                model.SelectedItems = cartItems;
                ViewBag.SelectedItemsParam = selectedItemsParam;
                return View("DatHang", model);
            }

            using (var transaction = db.Database.BeginTransaction())
            {
                try
                {
                    // 1. Lưu file bill chuyển khoản nếu có
                    string fileNameBill = null;
                    if (model.MaPTTT == "PTTT02" && billImage != null)
                    {
                        fileNameBill = "bill_ck_" + DateTime.Now.ToString("yyyyMMddHHmmssfff") + Path.GetExtension(billImage.FileName);
                        string folderPath = Server.MapPath("~/Images/Bills/");
                        if (!Directory.Exists(folderPath)) Directory.CreateDirectory(folderPath);

                        billImage.SaveAs(Path.Combine(folderPath, fileNameBill));
                    }

                    // 2. Tạo Mã Đơn Hàng tự động (VD: DH00000004)
                    string maDonHang = GenerateMaDonHang();

                    // 3. Khởi tạo đối tượng DON_HANG
                    var donHang = new DON_HANG
                    {
                        Ma_Don_Hang = maDonHang,
                        Ten_Nguoi_Nhan = model.HoTenNhan,
                        SDT_Nhan = model.SDTNhan,
                        Dia_Chi_Giao = model.DiaChiNhan,
                        Anh_Bill_CK = fileNameBill,
                        Ngay_Dat = DateTime.Now,
                        Ghi_Chu = model.GhiChu,
                        Ma_Khach_Hang = CurrentMaKhachHang,
                        Ma_PTTT = model.MaPTTT,
                        Ma_TTDH = "TTDH01",
                        Trang_Thai_Thanh_Toan = "CHUA_THANH_TOAN" // Cột mới thêm
                    };

                    db.DON_HANG.Add(donHang);

                    // 4. Thêm CHI_TIET_DON_HANG, CHI_TIET_COMBO_DONHANG & Cập nhật kho
                    foreach (var item in cartItems)
                    {
                        if (item.LoaiDoiTuong == "BIEN_THE")
                        {
                            var bienThe = db.BIEN_THE_SP.Find(item.MaDoiTuong);
                            if (bienThe == null || bienThe.So_Luong_Kho < item.SoLuongChon)
                            {
                                throw new Exception($"Sản phẩm '{item.TenSanPham}' không đủ số lượng trong kho!");
                            }

                            // Trừ kho thực tế của biến thể lẻ
                            bienThe.So_Luong_Kho -= item.SoLuongChon;

                            var ctDonHang = new CHI_TIET_DON_HANG
                            {
                                Ma_Don_Hang = maDonHang,
                                Ma_Doi_Tuong = item.MaDoiTuong,
                                Loai_Doi_Tuong = "BIEN_THE",
                                So_Luong_Mua = item.SoLuongChon,
                                Gia_Mua = item.GiaBanThucTe
                            };
                            db.CHI_TIET_DON_HANG.Add(ctDonHang);
                        }
                        else if (item.LoaiDoiTuong == "COMBO")
                        {
                            var combo = db.COMBO.Find(item.MaDoiTuong);
                            int khoCombo = CalculateComboStock(item.MaDoiTuong);
                            if (combo == null || item.SoLuongChon > khoCombo)
                            {
                                throw new Exception($"Gói '{item.TenSanPham}' không đủ số lượng cấu thành trong kho!");
                            }

                            // Thêm vào CHI_TIET_DON_HANG
                            var ctDonHang = new CHI_TIET_DON_HANG
                            {
                                Ma_Don_Hang = maDonHang,
                                Ma_Doi_Tuong = item.MaDoiTuong,
                                Loai_Doi_Tuong = "COMBO",
                                So_Luong_Mua = item.SoLuongChon,
                                Gia_Mua = item.GiaBanThucTe
                            };
                            db.CHI_TIET_DON_HANG.Add(ctDonHang);

                            // Bóc tách biến thể thành phần trong Combo để Lưu Lịch sử & Trừ kho
                            var chiTietCombos = db.CHI_TIET_COMBO
                                                  .Include(c => c.BIEN_THE_SP.SAN_PHAM)
                                                  .Where(c => c.Ma_Com_Bo == item.MaDoiTuong)
                                                  .ToList();

                            foreach (var ctCb in chiTietCombos)
                            {
                                int tongSoLuongTruKho = ctCb.So_Luong * item.SoLuongChon;

                                if (ctCb.BIEN_THE_SP.So_Luong_Kho < tongSoLuongTruKho)
                                {
                                    throw new Exception($"Thành phần '{ctCb.BIEN_THE_SP.SAN_PHAM.Ten_San_Pham}' trong gói Combo không đủ kho!");
                                }

                                // Trừ kho từng biến thể thành phần
                                ctCb.BIEN_THE_SP.So_Luong_Kho -= tongSoLuongTruKho;

                                

                                var cbDonHang = new CHI_TIET_COMBO_DONHANG
                                {
                                    Ma_Don_Hang = maDonHang,
                                    Ma_Com_Bo = item.MaDoiTuong,
                                    Ma_Bien_The_Goc = ctCb.Ma_Bien_The,
                                    Ten_San_Pham_Goc = ctCb.BIEN_THE_SP.SAN_PHAM.Ten_San_Pham,
                                    Ten_Bien_The_Goc = ((ctCb.BIEN_THE_SP?.MAU_SAC?.Ten_Mau == "None" ? "" : ctCb.BIEN_THE_SP?.MAU_SAC?.Ten_Mau) + " " + (ctCb.BIEN_THE_SP?.DUNGLUONG?.Dung_Luong == "None" ? "" : ctCb.BIEN_THE_SP?.DUNGLUONG?.Dung_Luong)).Trim(),
                                    So_Luong_Trong_Combo = ctCb.So_Luong
                                };
                                db.CHI_TIET_COMBO_DONHANG.Add(cbDonHang);
                            }
                        }
                    }

                    // 5. Thêm LICH_SU_DON_HANG
                    var lichSu = new LICH_SU_DON_HANG
                    {
                        Ma_LSDH = GenerateMaLichSuDonHang(),
                        Ghi_Chu = string.IsNullOrEmpty(CurrentMaKhachHang) ? "Khách vãng lai đặt đơn thành công" : "Khách hàng đặt đơn thành công",
                        Thoi_Gian = DateTime.Now,
                        Ma_Don_Hang = maDonHang,
                        Ma_Quan_Tri = "QT00001",
                        Ma_TTDH = "TTDH01"
                    };
                    db.LICH_SU_DON_HANG.Add(lichSu);

                    // 6. Xóa các sản phẩm/Combo đã mua khỏi giỏ hàng
                    RemoveItemsFromCart(arrSelectedKeys);

                    db.SaveChanges();
                    transaction.Commit();
                    if (model.MaPTTT == "PTTT03")
                    {
                        return RedirectToAction("CreateVNPayPayment", new { maDonHang = maDonHang });
                    }

                    return RedirectToAction("OrderSuccess", new { id = maDonHang });
                }
                catch (System.Data.Entity.Validation.DbEntityValidationException dbEx)
                {
                    transaction.Rollback();
                    var errorMessages = dbEx.EntityValidationErrors
                                            .SelectMany(x => x.ValidationErrors)
                                            .Select(x => x.PropertyName + ": " + x.ErrorMessage);

                    var fullErrorMessage = string.Join(" | ", errorMessages);
                    ModelState.AddModelError("", "Lỗi Validation Dữ Liệu: " + fullErrorMessage);

                    model.SelectedItems = cartItems;
                    ViewBag.SelectedItemsParam = selectedItemsParam;
                    return View("DatHang", model);
                }
                catch (System.Data.Entity.Infrastructure.DbUpdateException dbUpdateEx)
                {
                    transaction.Rollback();
                    var innerException = dbUpdateEx.InnerException;
                    while (innerException.InnerException != null)
                    {
                        innerException = innerException.InnerException;
                    }

                    ModelState.AddModelError("", "Lỗi SQL Database Chi Tiết: " + innerException.Message);

                    model.SelectedItems = cartItems;
                    ViewBag.SelectedItemsParam = selectedItemsParam;
                    return View("DatHang", model);
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    ModelState.AddModelError("", "Đặt hàng thất bại: " + (ex.InnerException?.Message ?? ex.Message));

                    model.SelectedItems = cartItems;
                    ViewBag.SelectedItemsParam = selectedItemsParam;
                    return View("DatHang", model);
                }
            }
        }
        #endregion
        #region 3. Tích Hợp Cổng Thanh Toán VNPay
        public ActionResult CreateVNPayPayment(string maDonHang)
        {
            var donHang = db.DON_HANG.FirstOrDefault(d => d.Ma_Don_Hang == maDonHang);
            if (donHang == null) return HttpNotFound();

            decimal tongTien = db.CHI_TIET_DON_HANG
                .Where(c => c.Ma_Don_Hang == maDonHang)
                .Sum(c => (decimal?)c.Gia_Mua * c.So_Luong_Mua) ?? 0;

            string vnp_Url = ConfigurationManager.AppSettings["vnp_Url"];
            string vnp_TmnCode = ConfigurationManager.AppSettings["vnp_TmnCode"];
            string vnp_HashSecret = ConfigurationManager.AppSettings["vnp_HashSecret"];
            string vnp_ReturnUrl = ConfigurationManager.AppSettings["vnp_ReturnUrl"];
            string vnpTxnRef = $"{donHang.Ma_Don_Hang}_{DateTime.Now:yyyyMMddHHmmss}";
            var vnpay = new VnPayLibrary();

            vnpay.AddRequestData("vnp_Version", "2.1.0");
            vnpay.AddRequestData("vnp_Command", "pay");
            vnpay.AddRequestData("vnp_TmnCode", vnp_TmnCode);
            vnpay.AddRequestData("vnp_Amount", ((long)(tongTien * 100)).ToString());
            vnpay.AddRequestData("vnp_CreateDate", DateTime.Now.ToString("yyyyMMddHHmmss"));
            vnpay.AddRequestData("vnp_CurrCode", "VND");
            vnpay.AddRequestData("vnp_IpAddr", Request.UserHostAddress ?? "127.0.0.1");
            vnpay.AddRequestData("vnp_Locale", "vn");
            vnpay.AddRequestData("vnp_OrderInfo", "Thanh toan don hang: " + donHang.Ma_Don_Hang);
            vnpay.AddRequestData("vnp_OrderType", "other");
            vnpay.AddRequestData("vnp_ReturnUrl", vnp_ReturnUrl);
            vnpay.AddRequestData("vnp_TxnRef", vnpTxnRef);

            string paymentUrl = vnpay.CreateRequestUrl(vnp_Url, vnp_HashSecret);
            return Redirect(paymentUrl);
        }

        public ActionResult VNPayReturn()
        {
            if (Request.QueryString.Count > 0)
            {
                string vnp_HashSecret = ConfigurationManager.AppSettings["vnp_HashSecret"] ?? "XNBCJFAKAZQSGTARRLGCHVZWCIOIGSHN";
                var vnpayData = Request.QueryString;
                var vnpay = new VnPayLibrary();

                foreach (string s in vnpayData)
                {
                    if (!string.IsNullOrEmpty(s) && s.StartsWith("vnp_"))
                    {
                        vnpay.AddResponseData(s, vnpayData[s]);
                    }
                }

                string rawTxnRef = vnpay.GetResponseData("vnp_TxnRef");
                string orderId = rawTxnRef.Contains("_") ? rawTxnRef.Split('_')[0] : rawTxnRef;

                string strTranNo = vnpay.GetResponseData("vnp_TransactionNo");
                long.TryParse(strTranNo, out long vnpayTranId);

                string vnp_ResponseCode = vnpay.GetResponseData("vnp_ResponseCode");
                string vnp_SecureHash = Request.QueryString["vnp_SecureHash"];
                string bankCode = vnpay.GetResponseData("vnp_BankCode");
                string payDateStr = vnpay.GetResponseData("vnp_PayDate");

                bool checkSignature = vnpay.ValidateSignature(vnp_SecureHash, vnp_HashSecret);

                var donHang = db.DON_HANG.FirstOrDefault(d => d.Ma_Don_Hang == orderId);

                if (donHang != null)
                {
                    // 1. THANH TOÁN THÀNH CÔNG
                    if (checkSignature && vnp_ResponseCode == "00")
                    {
                        donHang.Trang_Thai_Thanh_Toan = "DA_THANH_TOAN";
                        donHang.Ma_TTDH = "TTDH02"; 
                        donHang.Ma_Giao_Dich_VNP = vnpayTranId.ToString();
                        donHang.Ma_Ngan_Hang = bankCode;

                        if (DateTime.TryParseExact(payDateStr, "yyyyMMddHHmmss", null, System.Globalization.DateTimeStyles.None, out DateTime pDate))
                        {
                            donHang.Ngay_Thanh_Toan = pDate;
                        }

                        db.LICH_SU_DON_HANG.Add(new LICH_SU_DON_HANG
                        {
                            Ma_LSDH = GenerateMaLichSuDonHang(),
                            Ma_Don_Hang = donHang.Ma_Don_Hang,
                            Ma_Quan_Tri = "QT00001",
                            Ma_TTDH = "TTDH02",
                            Thoi_Gian = DateTime.Now,
                            Ghi_Chu = $"Thanh toán VNPay thành công. Mã GD: {vnpayTranId}"
                        });

                        db.SaveChanges();
                        ViewBag.Message = "Thanh toán thành công đơn hàng #" + orderId;
                        ViewBag.Success = true;

                        return RedirectToAction("OrderSuccess", new { id = donHang.Ma_Don_Hang });
                    }
                    // 2. THANH TOÁN THẤT BẠI HOẶC BẤM HỦY (KHÔNG XÓA ĐƠN)
                    else
                    {
                        donHang.Ma_TTDH = "TTDH06";
                        // Ghi nhận lịch sử thanh toán lỗi để đối soát
                        string loi = GetVnPayErrorMessage(vnp_ResponseCode);
                        db.LICH_SU_DON_HANG.Add(new LICH_SU_DON_HANG
                        {
                            Ma_LSDH = GenerateMaLichSuDonHang(),
                            Ma_Don_Hang = donHang.Ma_Don_Hang,
                            Ma_Quan_Tri = "QT00001",
                            Ma_TTDH = "TTDH06",
                            Thoi_Gian = DateTime.Now,
                            Ghi_Chu = $"Giao dịch VNPay chưa hoàn tất: {loi}"
                        });
                        db.SaveChanges();

                        TempData["WarningMessage"] = $"Đơn hàng #{orderId} chưa được thanh toán ({loi}). Bạn có thể thanh toán lại trong lịch sử đơn hàng.";

                        // Điều hướng về trang Lịch sử đơn hàng để khách thấy nút "Thanh toán lại"
                        if (!string.IsNullOrEmpty(CurrentMaKhachHang))
                        {
                            return RedirectToAction("LichSu");
                        }
                        return RedirectToAction("Index", "Home");
                    }
                }
            }

            TempData["ErrorMessage"] = "Giao dịch không hợp lệ!";
            return RedirectToAction("Index", "Home");
        }
        #endregion
        // Trang Đặt hàng thành công
        public ActionResult OrderSuccess(string id)
        {
            var donHang = db.DON_HANG.Include(d => d.PHUONG_THUC_TT).FirstOrDefault(d => d.Ma_Don_Hang == id);
            if (donHang == null) return RedirectToAction("Index", "Home");

            ViewBag.TongTien = db.CHI_TIET_DON_HANG
                                 .Where(c => c.Ma_Don_Hang == id)
                                 .Sum(c => (decimal?)(c.So_Luong_Mua * c.Gia_Mua)) ?? 0;

            return View(donHang);
        }

        #region Hàm Phụ Trợ (Helper Methods)
        private string GenerateMaDonHang()
        {
            string lastMaDH = db.DON_HANG
                                .OrderByDescending(x => x.Ma_Don_Hang)
                                .Select(x => x.Ma_Don_Hang)
                                .FirstOrDefault();

            return AutoGenerateKey.CreateNextCode(lastMaDH, "DH", 10);
        }

        private string GenerateMaLichSuDonHang()
        {
            string lastMaLSDH = db.LICH_SU_DON_HANG
                                .OrderByDescending(x => x.Ma_LSDH)
                                .Select(x => x.Ma_LSDH)
                                .FirstOrDefault();

            return AutoGenerateKey.CreateNextCode(lastMaLSDH, "LS", 10);
        }

        private List<GioHangItemViewModel> GetSelectedCartItems(List<string> selectedKeys)
        {
            var result = new List<GioHangItemViewModel>();

            if (!string.IsNullOrEmpty(CurrentMaKhachHang))
            {
                var dbCart = db.GIO_HANG.Where(g => g.Ma_Khach_Hang == CurrentMaKhachHang).ToList();

                foreach (var key in selectedKeys)
                {
                    var parts = key.Split('|');
                    string id = parts[0];
                    string type = parts.Length > 1 ? parts[1] : "BIEN_THE";

                    var item = dbCart.FirstOrDefault(g => g.Ma_Doi_Tuong == id && g.Loai_Doi_Tuong == type);
                    if (item != null)
                    {
                        if (type == "BIEN_THE")
                        {
                            var bt = db.BIEN_THE_SP.Find(id);
                            if (bt != null)
                            {
                                var sp = bt.SAN_PHAM;
                                decimal giaBan = CalculateRealPrice(bt.Ma_Bien_The, "BIEN_THE", bt.Gia_Goc);
                                string img = db.HINH_ANH.FirstOrDefault(h => h.Ma_San_Pham == sp.Ma_San_Pham)?.Duong_Dan_HA ?? "no-image.jpg";

                                result.Add(new GioHangItemViewModel
                                {
                                    MaDoiTuong = bt.Ma_Bien_The,
                                    LoaiDoiTuong = "BIEN_THE",
                                    MaSanPham = sp.Ma_San_Pham,
                                    TenSanPham = sp.Ten_San_Pham,
                                    MauSac = bt.MAU_SAC != null ? bt.MAU_SAC.Ten_Mau : "",
                                    DungLuong = bt.DUNGLUONG != null ? bt.DUNGLUONG.Dung_Luong : "",
                                    HinhAnh = img,
                                    GiaGoc = bt.Gia_Goc,
                                    GiaBanThucTe = giaBan,
                                    SoLuongChon = item.So_Luong_Chon
                                });
                            }
                        }
                        else if (type == "COMBO")
                        {
                            var combo = db.COMBO
                                          .Include("CHI_TIET_COMBO.BIEN_THE_SP.SAN_PHAM")
                                          .Include("CHI_TIET_COMBO.BIEN_THE_SP.MAU_SAC")
                                          .Include("CHI_TIET_COMBO.BIEN_THE_SP.DUNGLUONG")
                                          .FirstOrDefault(c => c.Ma_Com_Bo == id);

                            if (combo != null)
                            {
                                decimal giaBan = CalculateRealPrice(combo.Ma_Com_Bo, "COMBO", combo.Gia_Ban);

                                var danhSachThanhPhan = combo.CHI_TIET_COMBO.Select(ct => new ComboThanhPhanItem
                                {
                                    MaSanPham = ct.BIEN_THE_SP?.SAN_PHAM?.Ma_San_Pham,
                                    TenSanPham = ct.BIEN_THE_SP?.SAN_PHAM?.Ten_San_Pham ?? ct.Ma_Bien_The,
                                    TenBienThe = ((ct.BIEN_THE_SP?.MAU_SAC?.Ten_Mau ?? "") + " " + (ct.BIEN_THE_SP?.DUNGLUONG?.Dung_Luong ?? "")).Trim(),
                                    SoLuong = ct.So_Luong
                                }).ToList();

                                result.Add(new GioHangItemViewModel
                                {
                                    MaDoiTuong = combo.Ma_Com_Bo,
                                    LoaiDoiTuong = "COMBO",
                                    MaSanPham = combo.Ma_Com_Bo,
                                    TenSanPham = "[COMBO] " + combo.Ten_Com_Bo,
                                    MauSac = "Combo",
                                    DungLuong = "Chuẩn",
                                    HinhAnh = string.IsNullOrEmpty(combo.Hinh_Anh) ? "no-image.jpg" : combo.Hinh_Anh,
                                    GiaGoc = combo.Gia_Ban,
                                    GiaBanThucTe = giaBan,
                                    SoLuongChon = item.So_Luong_Chon,
                                    DanhSachThanhPhanCombo = danhSachThanhPhan
                                });
                            }
                        }
                    }
                }
            }
            else
            {
                var sessionCart = Session["GioHangSession"] as List<GioHangItemViewModel> ?? new List<GioHangItemViewModel>();
                foreach (var key in selectedKeys)
                {
                    var parts = key.Split('|');
                    string id = parts[0];
                    string type = parts.Length > 1 ? parts[1] : "BIEN_THE";

                    var item = sessionCart.FirstOrDefault(x => x.MaDoiTuong == id && x.LoaiDoiTuong == type);
                    if (item != null)
                    {
                        if (type == "COMBO" && (!item.DanhSachThanhPhanCombo.Any()))
                        {
                            var combo = db.COMBO
                                          .Include("CHI_TIET_COMBO.BIEN_THE_SP.SAN_PHAM")
                                          .Include("CHI_TIET_COMBO.BIEN_THE_SP.MAU_SAC")
                                          .Include("CHI_TIET_COMBO.BIEN_THE_SP.DUNGLUONG")
                                          .FirstOrDefault(c => c.Ma_Com_Bo == id);

                            if (combo != null)
                            {
                                item.DanhSachThanhPhanCombo = combo.CHI_TIET_COMBO.Select(ct => new ComboThanhPhanItem
                                {
                                    MaSanPham = ct.BIEN_THE_SP?.SAN_PHAM?.Ma_San_Pham,
                                    TenSanPham = ct.BIEN_THE_SP?.SAN_PHAM?.Ten_San_Pham ?? ct.Ma_Bien_The,
                                    TenBienThe = ((ct.BIEN_THE_SP?.MAU_SAC?.Ten_Mau ?? "") + " " + (ct.BIEN_THE_SP?.DUNGLUONG?.Dung_Luong ?? "")).Trim(),
                                    SoLuong = ct.So_Luong
                                }).ToList();
                            }
                        }
                        result.Add(item);
                    }
                }
            }

            return result;
        }

        private void RemoveItemsFromCart(List<string> selectedKeys)
        {
            if (!string.IsNullOrEmpty(CurrentMaKhachHang))
            {
                foreach (var key in selectedKeys)
                {
                    var parts = key.Split('|');
                    string id = parts[0];
                    string type = parts.Length > 1 ? parts[1] : "BIEN_THE";

                    var itemToDelete = db.GIO_HANG.FirstOrDefault(g => g.Ma_Khach_Hang == CurrentMaKhachHang
                                                                    && g.Ma_Doi_Tuong == id
                                                                    && g.Loai_Doi_Tuong == type);
                    if (itemToDelete != null)
                    {
                        db.GIO_HANG.Remove(itemToDelete);
                    }
                }
            }
            else
            {
                var sessionCart = Session["GioHangSession"] as List<GioHangItemViewModel>;
                if (sessionCart != null)
                {
                    foreach (var key in selectedKeys)
                    {
                        var parts = key.Split('|');
                        string id = parts[0];
                        string type = parts.Length > 1 ? parts[1] : "BIEN_THE";

                        sessionCart.RemoveAll(x => x.MaDoiTuong == id && x.LoaiDoiTuong == type);
                    }
                    Session["GioHangSession"] = sessionCart;
                }
            }
        }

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
                if (km.Don_Vi == "%") return giaGoc - (giaGoc * (km.Muc_Giam_Gia / 100m));
                if (km.Don_Vi == "VND" || km.Don_Vi == "Đồng") return Math.Max(0, giaGoc - km.Muc_Giam_Gia);
            }
            return giaGoc;
        }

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

                int possibleFromThisVariant = ct.BIEN_THE_SP.So_Luong_Kho / ct.So_Luong;

                if (possibleFromThisVariant < maxComboPossible)
                {
                    maxComboPossible = possibleFromThisVariant;
                }
            }

            return maxComboPossible == int.MaxValue ? 0 : maxComboPossible;
        }
        #endregion

        public ActionResult LichSu()
        {
            if (string.IsNullOrEmpty(CurrentMaKhachHang))
            {
                TempData["ErrorMessage"] = "Vui lòng đăng nhập để xem lịch sử đơn hàng!";
                return RedirectToAction("Login", "Account");
            }
            try
            {
                db.Database.ExecuteSqlCommand("EXEC sp_AutoCancelExpiredVNPayOrders");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Lỗi chạy dọn đơn: " + ex.Message);
            }
            // 1. Query lấy danh sách đơn hàng của Khách hàng
            var dsDonHang = db.DON_HANG
                              .Include(d => d.TRANG_THAI_DH)
                              .Include(d => d.PHUONG_THUC_TT)
                              .Include(d => d.CHI_TIET_DON_HANG)
                              .Include(d => d.CHI_TIET_COMBO_DONHANG) // Nạp bảng CHI_TIET_COMBO_DONHANG
                              .Include(d => d.LICH_SU_DON_HANG.Select(l => l.TRANG_THAI_DH))
                              .Where(d => d.Ma_Khach_Hang == CurrentMaKhachHang)
                              .OrderByDescending(d => d.Ngay_Dat)
                              .ToList();

            // 2. Tập hợp tất cả mã biến thể lẻ có trong các đơn hàng (Loai_Doi_Tuong == "BIEN_THE")
            var listMaBienTheLe = dsDonHang
                .SelectMany(d => d.CHI_TIET_DON_HANG)
                .Where(ct => ct.Loai_Doi_Tuong == "BIEN_THE")
                .Select(ct => ct.Ma_Doi_Tuong)
                .Distinct()
                .ToList();

            // Query bảng BIEN_THE_SP kèm Sản phẩm, Màu sắc, Dung lượng, Hình ảnh
            var dictBienThe = db.BIEN_THE_SP
                .Include(b => b.SAN_PHAM)
                .Include(b => b.SAN_PHAM.HINH_ANH)
                .Include(b => b.MAU_SAC)
                .Include(b => b.DUNGLUONG)
                .Where(b => listMaBienTheLe.Contains(b.Ma_Bien_The))
                .ToDictionary(b => b.Ma_Bien_The, b => b);

            // 3. Tập hợp tất cả mã Combo có trong các đơn hàng (Loai_Doi_Tuong == "COMBO")
            var listMaCombo = dsDonHang
                .SelectMany(d => d.CHI_TIET_DON_HANG)
                .Where(ct => ct.Loai_Doi_Tuong == "COMBO")
                .Select(ct => ct.Ma_Doi_Tuong)
                .Distinct()
                .ToList();

            var dictCombo = db.COMBO
                .Where(c => listMaCombo.Contains(c.Ma_Com_Bo))
                .ToDictionary(c => c.Ma_Com_Bo, c => c);

            // Truyền 2 Dictionary sang ViewBag
            ViewBag.DictBienThe = dictBienThe;
            ViewBag.DictCombo = dictCombo;

            return View("~/Views/Home/TrackOrder.cshtml", dsDonHang);
        }
        private void HoanTraKhoVaKhoiPhucGioHang(DON_HANG donHang)
        {
            if (donHang == null || donHang.CHI_TIET_DON_HANG == null)
                return;

            var listChiTiet = donHang.CHI_TIET_DON_HANG.ToList();

            // =========================================================
            // 1. HOÀN LẠI KHO
            // =========================================================

            foreach (var ct in listChiTiet)
            {
                // -----------------------------------------------------
                // SẢN PHẨM LẺ
                // -----------------------------------------------------
                if (ct.Loai_Doi_Tuong == "BIEN_THE")
                {
                    var bienThe = db.BIEN_THE_SP.Find(ct.Ma_Doi_Tuong);

                    if (bienThe != null)
                    {
                        bienThe.So_Luong_Kho += ct.So_Luong_Mua;
                    }
                }

                // -----------------------------------------------------
                // COMBO
                // -----------------------------------------------------
                else if (ct.Loai_Doi_Tuong == "COMBO")
                {
                    var chiTietCombos = db.CHI_TIET_COMBO
                                          .Where(c => c.Ma_Com_Bo == ct.Ma_Doi_Tuong)
                                          .ToList();

                    foreach (var ctCb in chiTietCombos)
                    {
                        var bienThe = db.BIEN_THE_SP.Find(ctCb.Ma_Bien_The);

                        if (bienThe != null)
                        {
                            bienThe.So_Luong_Kho +=
                                ctCb.So_Luong * ct.So_Luong_Mua;
                        }
                    }
                }
            }


            // =========================================================
            // 2. KHÔI PHỤC GIỎ HÀNG
            //
            // CHỈ phục hồi những item thực sự có trong
            // CHI_TIET_DON_HANG.
            //
            // Không phục hồi thành phần Combo thành sản phẩm riêng.
            // =========================================================

            foreach (var ct in listChiTiet)
            {
                // =====================================================
                // KHÁCH ĐÃ ĐĂNG NHẬP
                // =====================================================
                if (!string.IsNullOrEmpty(donHang.Ma_Khach_Hang))
                {
                    var existCart = db.GIO_HANG.FirstOrDefault(g =>
                        g.Ma_Khach_Hang == donHang.Ma_Khach_Hang &&
                        g.Ma_Doi_Tuong == ct.Ma_Doi_Tuong &&
                        g.Loai_Doi_Tuong == ct.Loai_Doi_Tuong);

                    if (existCart == null)
                    {
                        db.GIO_HANG.Add(new GIO_HANG
                        {
                            Ma_Khach_Hang = donHang.Ma_Khach_Hang,
                            Ma_Doi_Tuong = ct.Ma_Doi_Tuong,
                            Loai_Doi_Tuong = ct.Loai_Doi_Tuong,
                            So_Luong_Chon = ct.So_Luong_Mua
                        });
                    }
                    else
                    {
                        existCart.So_Luong_Chon += ct.So_Luong_Mua;
                    }
                }

                // =====================================================
                // KHÁCH VÃNG LAI
                // =====================================================
                else
                {
                    var sessionCart =
                        Session["GioHangSession"]
                        as List<GioHangItemViewModel>
                        ?? new List<GioHangItemViewModel>();

                    var exist = sessionCart.FirstOrDefault(x =>
                        x.MaDoiTuong == ct.Ma_Doi_Tuong &&
                        x.LoaiDoiTuong == ct.Loai_Doi_Tuong);

                    if (exist != null)
                    {
                        exist.SoLuongChon += ct.So_Luong_Mua;
                    }
                    else
                    {
                        // =================================================
                        // KHÔI PHỤC COMBO
                        // =================================================
                        if (ct.Loai_Doi_Tuong == "COMBO")
                        {
                            var combo = db.COMBO.Find(ct.Ma_Doi_Tuong);

                            var ctCombos = db.CHI_TIET_COMBO
                                             .Include(c => c.BIEN_THE_SP.SAN_PHAM)
                                             .Include(c => c.BIEN_THE_SP.MAU_SAC)
                                             .Include(c => c.BIEN_THE_SP.DUNGLUONG)
                                             .Where(c => c.Ma_Com_Bo == ct.Ma_Doi_Tuong)
                                             .ToList();

                            var danhSachThanhPhan =
                                ctCombos.Select(c => new ComboThanhPhanItem
                                {
                                    MaSanPham =
                                        c.BIEN_THE_SP?.SAN_PHAM?.Ma_San_Pham,

                                    TenSanPham =
                                        c.BIEN_THE_SP?.SAN_PHAM?.Ten_San_Pham
                                        ?? c.Ma_Bien_The,

                                    TenBienThe =
                                        (
                                            (c.BIEN_THE_SP?.MAU_SAC?.Ten_Mau ?? "") +
                                            " " +
                                            (c.BIEN_THE_SP?.DUNGLUONG?.Dung_Luong ?? "")
                                        ).Trim(),

                                    SoLuong = c.So_Luong,

                                    GiaGoc =
                                        c.BIEN_THE_SP?.Gia_Goc ?? 0
                                }).ToList();

                            sessionCart.Add(new GioHangItemViewModel
                            {
                                MaDoiTuong = ct.Ma_Doi_Tuong,
                                LoaiDoiTuong = "COMBO",

                                MaSanPham = ct.Ma_Doi_Tuong,

                                TenSanPham =
                                    combo != null
                                        ? "[COMBO] " + combo.Ten_Com_Bo
                                        : "[COMBO]",

                                MauSac = "Combo",
                                DungLuong = "Chuẩn",

                                HinhAnh =
                                    string.IsNullOrEmpty(combo?.Hinh_Anh)
                                        ? "no-image.jpg"
                                        : combo.Hinh_Anh,

                                GiaGoc =
                                    combo?.Gia_Ban ?? ct.Gia_Mua,

                                GiaBanThucTe = ct.Gia_Mua,

                                SoLuongChon = ct.So_Luong_Mua,

                                SoLuongKho =
                                    CalculateComboStock(ct.Ma_Doi_Tuong),

                                DanhSachThanhPhanCombo =
                                    danhSachThanhPhan,

                                DanhSachBienTheCungSP =
                                    new List<BIEN_THE_SP>()
                            });
                        }

                        // =================================================
                        // KHÔI PHỤC SẢN PHẨM LẺ
                        // =================================================
                        else
                        {
                            var bt = db.BIEN_THE_SP
                                      .Include(b => b.SAN_PHAM)
                                      .Include(b => b.MAU_SAC)
                                      .Include(b => b.DUNGLUONG)
                                      .FirstOrDefault(
                                          b => b.Ma_Bien_The == ct.Ma_Doi_Tuong
                                      );

                            if (bt != null)
                            {
                                sessionCart.Add(new GioHangItemViewModel
                                {
                                    MaDoiTuong = ct.Ma_Doi_Tuong,
                                    LoaiDoiTuong = "BIEN_THE",

                                    MaSanPham =
                                        bt.SAN_PHAM?.Ma_San_Pham,

                                    TenSanPham =
                                        bt.SAN_PHAM?.Ten_San_Pham,

                                    MauSac =
                                        bt.MAU_SAC?.Ten_Mau ?? "",

                                    DungLuong =
                                        bt.DUNGLUONG?.Dung_Luong ?? "",

                                    HinhAnh =
                                        db.HINH_ANH
                                          .FirstOrDefault(h =>
                                              h.Ma_San_Pham ==
                                              bt.Ma_San_Pham)
                                          ?.Duong_Dan_HA
                                        ?? "no-image.jpg",

                                    SoLuongChon =
                                        ct.So_Luong_Mua,

                                    GiaBanThucTe =
                                        ct.Gia_Mua,

                                    GiaGoc =
                                        bt.Gia_Goc,

                                    SoLuongKho =
                                        bt.So_Luong_Kho,

                                    DanhSachBienTheCungSP =
                                        db.BIEN_THE_SP
                                          .Where(b =>
                                              b.Ma_San_Pham ==
                                              bt.Ma_San_Pham)
                                          .ToList(),

                                    DanhSachThanhPhanCombo =
                                        new List<ComboThanhPhanItem>()
                                });
                            }
                        }
                    }

                    Session["GioHangSession"] = sessionCart;
                }
            }
        }
        private string GetVnPayErrorMessage(string responseCode)
        {
            switch (responseCode)
            {
                case "24": return "Bạn vừa hủy giao dịch thanh toán VNPay. Vui lòng thử lại !";
                case "07": return "Giao dịch bị nghi ngờ gian lận. Vui lòng liên hệ ngân hàng hoặc thử lại!";
                case "09": return "Thẻ/Tài khoản của bạn chưa đăng ký dịch vụ Internet Banking!";
                case "10": return "Bạn đã xác thực thông tin thẻ/tài khoản không chính xác quá 3 lần!";
                case "11": return "Đã hết hạn chờ thanh toán. Vui lòng thực hiện lại!";
                case "12": return "Thẻ/Tài khoản của bạn đang bị khóa!";
                case "13": return "Bạn đã nhập sai mật khẩu xác thực OTP. Vui lòng thử lại!";
                case "51": return "Tài khoản của bạn không đủ số dư để thực hiện giao dịch!";
                case "65": return "Tài khoản của bạn đã vượt quá hạn mức giao dịch trong ngày!";
                case "75": return "Ngân hàng thanh toán đang bảo trì. Vui lòng chọn phương thức khác!";
                case "79": return "Nhập sai mật khẩu thanh toán quá số lần quy định!";
                default: return $"Thanh toán VNPay không thành công (Mã lỗi: {responseCode}). Vui lòng thử lại!";
            }
        }
        // GET: /DatHang/RePaymentVNPay?maDonHang=DH00000001
        public ActionResult RePaymentVNPay(string maDonHang)

        {
            try
            {
                db.Database.ExecuteSqlCommand("EXEC sp_AutoCancelExpiredVNPayOrders");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Lỗi chạy dọn đơn: " + ex.Message);
            }
            var donHang = db.DON_HANG.FirstOrDefault(d => d.Ma_Don_Hang == maDonHang);

            if (donHang == null) return HttpNotFound();
           

            // Chỉ cho phép thanh toán lại nếu đơn chưa thanh toán và chưa bị hủy
            if (donHang.Trang_Thai_Thanh_Toan == "DA_THANH_TOAN" || donHang.Ma_TTDH == "TTDH05")
            {
                TempData["ErrorMessage"] = "Đơn hàng này đã được thanh toán hoặc đã bị hủy!";
                return RedirectToAction("LichSu");
            }

            return RedirectToAction("CreateVNPayPayment", new { maDonHang = maDonHang });
        }

        // POST: /DatHang/CancelOrder
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CancelOrder(string maDonHang)
        {
            try
            {
                db.Database.ExecuteSqlCommand("EXEC sp_AutoCancelExpiredVNPayOrders");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Lỗi chạy dọn đơn: " + ex.Message);
            }
            var donHang = db.DON_HANG
                            .Include(d => d.CHI_TIET_DON_HANG)
                            .FirstOrDefault(d => d.Ma_Don_Hang == maDonHang && d.Ma_Khach_Hang == CurrentMaKhachHang);
            if (donHang != null && donHang.Ma_TTDH == "TTDH05")
            {
                TempData["WarningMessage"] = $"Đơn hàng #{maDonHang} đã được hệ thống tự động hủy và hoàn kho do quá hạn thanh toán.";
                return RedirectToAction("LichSu");
            }
            if (donHang != null && donHang.Trang_Thai_Thanh_Toan == "CHUA_THANH_TOAN" )
            {
                using (var transaction = db.Database.BeginTransaction())
                {
                    try
                    {
                        HoanTraKho(donHang);
                        donHang.Ma_TTDH = "TTDH05";
                        // 3. Ghi log lịch sử
                        db.LICH_SU_DON_HANG.Add(new LICH_SU_DON_HANG
                        {
                            Ma_LSDH = GenerateMaLichSuDonHang(),
                            Ma_Don_Hang = donHang.Ma_Don_Hang,
                            Ma_Quan_Tri = "QT00001",
                            Ma_TTDH = "TTDH05",
                            Thoi_Gian = DateTime.Now,
                            Ghi_Chu = "Khách hàng chủ động hủy đơn hàng chưa thanh toán"
                        });

                        db.SaveChanges();
                        transaction.Commit();
                        TempData["SuccessMessage"] = $"Đã hủy thành công đơn hàng #{maDonHang}.";
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        TempData["ErrorMessage"] = "Lỗi khi hủy đơn hàng: " + ex.Message;
                    }
                }
            }
            if (string.IsNullOrEmpty(CurrentMaKhachHang))
            {
                return RedirectToAction("Index", "Home");
            }
            return RedirectToAction("LichSu");
        }

        // Tách riêng hàm chỉ hoàn kho (không nhét ngược lại giỏ hàng)
        private void HoanTraKho(DON_HANG donHang)
        {
            if (donHang?.CHI_TIET_DON_HANG == null) return;

            foreach (var ct in donHang.CHI_TIET_DON_HANG)
            {
                if (ct.Loai_Doi_Tuong == "BIEN_THE")
                {
                    var bt = db.BIEN_THE_SP.Find(ct.Ma_Doi_Tuong);
                    if (bt != null) bt.So_Luong_Kho += ct.So_Luong_Mua;
                }
                else if (ct.Loai_Doi_Tuong == "COMBO")
                {
                    var chiTietCombos = db.CHI_TIET_COMBO.Where(c => c.Ma_Com_Bo == ct.Ma_Doi_Tuong).ToList();
                    foreach (var ctCb in chiTietCombos)
                    {
                        var bt = db.BIEN_THE_SP.Find(ctCb.Ma_Bien_The);
                        if (bt != null) bt.So_Luong_Kho += ctCb.So_Luong * ct.So_Luong_Mua;
                    }
                }
            }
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