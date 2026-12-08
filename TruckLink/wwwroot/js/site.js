document.addEventListener("DOMContentLoaded", function () {
    // 1. Bật/tắt hiển thị mật khẩu
    document.querySelectorAll("[data-toggle-password]").forEach(function (button) {
        button.addEventListener("click", function () {
            var targetId = button.getAttribute("data-toggle-password");
            var input = document.getElementById(targetId);
            if (!input) return;

            var isHidden = input.type === "password";
            input.type = isHidden ? "text" : "password";
            button.textContent = isHidden ? "Ẩn" : "Hiện";
            button.setAttribute("aria-pressed", String(isHidden));
        });
    });

    // 2. Chuyển đổi vai trò Tài xế / Chủ hàng trên màn hình Đăng ký
    var roleInput = document.getElementById("SelectedRole");
    var roleButtons = document.querySelectorAll("[data-role-choice]");
    var addressGroup = document.getElementById("register-address-group");
    var addressInput = document.getElementById("Address");
    var fullNameLabel = document.getElementById("register-fullname-label");
    var fullNameInput = document.getElementById("FullName");
    var roleHint = document.getElementById("register-role-hint");

    function applyRegisterRole(role) {
        if (!roleInput) return;
        var normalized = role === "Shipper" ? "Shipper" : "Driver";
        roleInput.value = normalized;

        roleButtons.forEach(function (btn) {
            var isMatch = btn.getAttribute("data-role-choice") === normalized;
            btn.classList.toggle("is-active", isMatch);
            btn.setAttribute("aria-pressed", String(isMatch));
        });

        if (normalized === "Shipper") {
            if (addressGroup) addressGroup.classList.remove("d-none");
            if (addressInput) addressInput.setAttribute("required", "required");
            if (fullNameLabel) fullNameLabel.textContent = "Họ tên hoặc Tên doanh nghiệp";
            if (fullNameInput) fullNameInput.placeholder = "VD: Công ty Vận tải Hoàng Minh hoặc Nguyễn Văn A";
            if (roleHint) {
                roleHint.textContent = "Chủ hàng có thể đăng chuyến vận tải, lọc hồ sơ vận chuyển và theo dõi hành trình hàng hóa.";
            }
        } else {
            if (addressGroup) addressGroup.classList.add("d-none");
            if (addressInput) addressInput.removeAttribute("required");
            if (fullNameLabel) fullNameLabel.textContent = "Họ và tên tài xế";
            if (fullNameInput) fullNameInput.placeholder = "VD: Trần Văn Bình";
            if (roleHint) {
                roleHint.textContent = "Tài xế cần hoàn tất xác minh hồ sơ cá nhân và phương tiện trước khi được phép nhận chuyến.";
            }
        }
    }

    if (roleInput && roleButtons.length > 0) {
        applyRegisterRole(roleInput.value);
        roleButtons.forEach(function (btn) {
            btn.addEventListener("click", function () {
                applyRegisterRole(btn.getAttribute("data-role-choice"));
            });
        });
    }
});

document.addEventListener("DOMContentLoaded", function () {
    // Hiện/ẩn chọn Container 20ft/40ft theo loại phương tiện hỗ trợ
    var vehicleTypeSelect = document.getElementById("vehicle-type-select");
    var containerGroup = document.getElementById("container-size-group");
    if (vehicleTypeSelect && containerGroup) {
        var supportedIds = (vehicleTypeSelect.getAttribute("data-container-types") || "")
            .split(",")
            .filter(Boolean);

        function syncContainerVisibility() {
            var val = vehicleTypeSelect.value;
            var supports = supportedIds.indexOf(val) !== -1;
            containerGroup.classList.toggle("d-none", !supports);
            if (!supports) {
                var sel = containerGroup.querySelector("select");
                if (sel) sel.value = "";
            }
        }

        syncContainerVisibility();
        vehicleTypeSelect.addEventListener("change", syncContainerVisibility);
    }
});

document.addEventListener("DOMContentLoaded", function () {
    var badge = document.getElementById("tl-notif-badge");
    if (badge) {
        fetch("/Notifications/UnreadCount", { credentials: "same-origin" })
            .then(function (res) { return res.ok ? res.json() : null; })
            .then(function (data) {
                if (data && typeof data.count === "number" && data.count > 0) {
                    badge.textContent = data.count > 99 ? "99+" : String(data.count);
                    badge.classList.remove("d-none");
                }
            })
            .catch(function () { });
    }
});

document.addEventListener("DOMContentLoaded", function () {
    // Hiển thị trạng thái đang xử lý khi submit form để tránh bấm đúp
    document.querySelectorAll("form").forEach(function (form) {
        form.addEventListener("submit", function () {
            if (typeof jQuery !== "undefined" && jQuery.validator && jQuery(form).data("validator") && !jQuery(form).valid()) {
                return;
            }
            var btn = form.querySelector("button[type='submit'][data-loading-text]");
            if (btn) {
                btn.disabled = true;
                btn.textContent = btn.getAttribute("data-loading-text");
            }
        });
    });
});
