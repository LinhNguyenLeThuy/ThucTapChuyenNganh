function initShippingStatusModal() {
    // Sử dụng Event Delegation để nhận sự kiện bấm ngay cả khi bảng nạp bằng AJAX
    $(document).off('click', '.btn-open-update-modal').on('click', '.btn-open-update-modal', function () {
        var orderId = $(this).data('id');
        var currentStatus = $(this).data('status');

        $('#modal-hidden-order-id').val(orderId);
        $('#modal-display-order-id').text('#' + orderId);
        $('#textarea-ghiChu').val('');

        var $selectStatus = $('#select-maTrangThaiMoi');
        $selectStatus.empty();

        if (currentStatus === "TTDH02") {
            $selectStatus.append('<option value="TTDH03" selected>TTDH03 - Nhận giao đơn (Đang đi giao)</option>');
            $('#textarea-ghiChu').val('Shipper nhận đơn và bắt đầu vận chuyển');
        }
        else if (currentStatus === "TTDH03") {
            $selectStatus.append('<option value="TTDH03">TTDH03 - Nhận giao đơn (Đang đi giao)</option>');
            $selectStatus.append('<option value="TTDH04" selected>TTDH04 - Đã giao hàng thành công</option>');
            $selectStatus.append('<option value="TTDH05">TTDH05 - Giao hàng thất bại / Hủy đơn</option>');
            $('#textarea-ghiChu').val('Giao hàng thành công');
        }

        $selectStatus.off('change').on('change', function () {
            var selectedVal = $(this).val();
            if (selectedVal === "TTDH04") {
                $('#textarea-ghiChu').val('Giao hàng thành công');
            } else if (selectedVal === "TTDH05") {
                $('#textarea-ghiChu').val('Giao hàng thất bại (Khách không nhận / Không liên lạc được)');
            } else if (selectedVal === "TTDH03") {
                $('#textarea-ghiChu').val('Shipper nhận đơn và bắt đầu vận chuyển');
            }
        });

        $('#updateStatusModal').modal('show');
    });
}

// Tự động chạy khi DOM sẵn sàng
$(document).ready(function () {
    initShippingStatusModal();
});
