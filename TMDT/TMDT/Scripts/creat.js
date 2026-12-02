$(document).ready(function () {

    // 1. SỰ KIỆN CHO KHỐI: NHÓM QUYỀN
    // Bấm nút "Thêm nhanh" góc trên giao diện chính: Cài đặt chế độ Thêm mới
    $('[data-target="#modalNhomQuyen"]').on('click', function () {
        $('#popSharedModeNQ').val('create');
        $('#titleNhomQuyenModal').html('<i class="fas fa-user-shield text-info me-2"></i>Thêm Nhóm Quyền Mới');
        $('#popSharedTenNQ, #popSharedMoTaNQ').val('');
        // Gọi AJAX lấy mã tự động tiếp theo cấp cho ô input (nếu cần thiết)
    });
    // Bấm nút SỬA trên từng Card Nhóm Quyền
    $(document).on('click', '.btn-edit-nq', function (e) {
        e.preventDefault(); e.stopPropagation(); // Chặn lan truyền click vào checkbox
        var parent = $(this).closest('.custom-box');
        var id = parent.data('id');
        var name = parent.find('.lbl-name').text().trim();
        var desc = parent.find('.lbl-desc').text().trim();

        // Đổ dữ liệu vào Modal và chuyển chế độ sang 'edit'
        $('#popSharedModeNQ').val('edit');
        $('#titleNhomQuyenModal').html('<i class="fas fa-pen text-warning me-2"></i>Cập Nhật Nhóm Quyền');
        $('#popSharedMaNQ').val(id);
        $('#popSharedTenNQ').val(name);
        $('#popSharedMoTaNQ').val(desc);
        $('#modalNhomQuyen').modal('show');
    });

    // Bấm nút XÓA trên từng Card Nhóm Quyền
    $(document).on('click', '.btn-delete-nq', function (e) {
        e.preventDefault(); e.stopPropagation();
        var parent = $(this).closest('.custom-box');
        var id = parent.data('id');
        var name = parent.find('.lbl-name').text().trim();

        if (confirm(`Bạn chắc chắn muốn xóa nhóm quyền "${name}"?`)) {
            $.post('/NQ_MENU/DeleteNhomQuyen', { id: id }, function (res) {
                if (res.success) {
                    parent.remove(); // Xóa thẳng element khỏi màn hình không reload
                } else { alert(res.message); }
            });
        }
    });

    // Sự kiện khi bấm nút LƯU LẠI trên Modal Nhóm quyền
    $('#btnSharedSaveNhomQuyen').off('click').on('click', function () {
        var mode = $('#popSharedModeNQ').val();
        var ma = $('#popSharedMaNQ').val().trim();
        var ten = $('#popSharedTenNQ').val().trim();
        var mota = $('#popSharedMoTaNQ').val().trim();

        if (!ten) { alert('Vui lòng nhập Tên nhóm quyền!'); return; }

        var targetUrl = (mode === 'edit') ? '/NQ_MENU/UpdateNhomQuyen' : '/NQ_MENU/NhomQuyen';

        $.ajax({
            url: targetUrl,
            type: 'POST',
            data: { Ma_Nhom_Quyen: ma, Ten_Nhom_Quyen: ten, Mo_Ta: mota },
            success: function (res) {
                if (res.success) {
                    if (mode === 'edit') {
                        // Tìm đúng phần tử trên UI để cập nhật lại thông tin mới
                        var targetCard = $(`.custom-box[data-id="${res.data.id}"]`);
                        targetCard.find('.lbl-name').text(res.data.name);
                        targetCard.find('.lbl-desc').text(res.data.desc);
                    } else {
                        // Nếu là thêm mới -> Bắn sự kiện vẽ thêm hàng mới vào Area (Xem EventListener ở View)
                        window.dispatchEvent(new CustomEvent('GlobalNhomQuyenCreated', { detail: res.data }));
                    }
                    $('#modalNhomQuyen').modal('hide');
                } else { alert(res.message); }
            }
        });
    });


    // 2. SỰ KIỆN CHO KHỐI: MENU
    // Bấm nút "Thêm nhanh" gốc của Menu
    $('[data-target="#modalMenu"]').on('click', function () {
        $('#popSharedModeMenu').val('create');
        $('#modalMenu .modal-title').html('<i class="fas fa-folder text-success me-2"></i>Thêm Menu Mới');
        $('#popSharedTenMenu, #popSharedUrlMenu').val('');
        // Đối với mã Menu, nếu Create thì cho hiển thị mã tự động sinh từ partial view
    });

    // Bấm nút SỬA trên từng Card Menu
    $(document).on('click', '.btn-edit-menu', function (e) {
        e.preventDefault(); e.stopPropagation();
        var parent = $(this).closest('.custom-box');
        var id = parent.data('id');
        var name = parent.find('.lbl-name').text().trim();
        var url = parent.find('.lbl-url text').text().trim(); // Lấy ruột thẻ code

        $('#popSharedModeMenu').val('edit');
        $('#modalMenu .modal-title').html('<i class="fas fa-pen text-warning me-2"></i>Cập Nhật Menu');
        $('#popSharedMaMenu').val(id);
        $('#popSharedTenMenu').val(name);
        $('#popSharedUrlMenu').val(url);

        $('#modalMenu').modal('show');
    });

    // Bấm nút XÓA trên từng Card Menu
    $(document).on('click', '.btn-delete-menu', function (e) {
        e.preventDefault(); e.stopPropagation();
        var parent = $(this).closest('.custom-box');
        var id = parent.data('id');
        var name = parent.find('.lbl-name').text().trim();

        if (confirm(`Bạn có chắc muốn xóa menu "${name}" không?`)) {
            $.post('/NQ_MENU/DeleteMenu', { id: id }, function (res) {
                if (res.success) { parent.remove(); } else { alert(res.message); }
            });
        }
    });

    // Sự kiện khi bấm nút LƯU LẠI trên Modal Menu
    $('#btnSharedSaveMenu').off('click').on('click', function () {
        var mode = $('#popSharedModeMenu').val();
        var ma = $('#popSharedMaMenu').val().trim();
        var ten = $('#popSharedTenMenu').val().trim();
        var url = $('#popSharedUrlMenu').val().trim();

        if (!ma || !ten || !url) { alert('Vui lòng điền đầy đủ thông tin!'); return; }

        var targetUrl = (mode === 'edit') ? '/NQ_MENU/UpdateMenu' : '/NQ_MENU/Menu';

        $.ajax({
            url: targetUrl,
            type: 'POST',
            data: { Ma_Menu: ma, Ten_Menu: ten, Duong_Dan_URL: url },
            success: function (res) {
                if (res.success) {
                    if (mode === 'edit') {
                        var targetCard = $(`.custom-box[data-id="${res.data.id}"]`);
                        targetCard.find('.lbl-name').text(res.data.name);
                        targetCard.find('.lbl-url code').text(res.data.url);
                    } else {
                        window.dispatchEvent(new CustomEvent('GlobalMenuCreated', { detail: res.data }));
                    }
                    $('#modalMenu').modal('hide');
                } else { alert(res.message); }
            }
        });
    });
});