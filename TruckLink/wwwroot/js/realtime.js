(function () {
    if (typeof signalR === "undefined") {
        return;
    }

    var badge = document.getElementById("tl-notif-badge");
    var toastContainer = document.getElementById("tl-toast-container");

    function incrementUnreadBadge() {
        if (!badge) return;
        var current = parseInt(badge.textContent || "0", 10);
        if (isNaN(current)) current = 0;
        var next = current + 1;
        badge.textContent = next > 99 ? "99+" : String(next);
        badge.classList.remove("d-none");
    }

    function showRealtimeToast(data) {
        if (!toastContainer || typeof bootstrap === "undefined") return;

        var toastEl = document.createElement("div");
        toastEl.className = "toast border-0 shadow-sm";
        toastEl.setAttribute("role", "alert");
        toastEl.setAttribute("aria-live", "assertive");
        toastEl.setAttribute("aria-atomic", "true");

        var header = document.createElement("div");
        header.className = "toast-header bg-primary text-white";

        var titleEl = document.createElement("strong");
        titleEl.className = "me-auto";
        titleEl.textContent = data && data.title ? data.title : "Thông báo mới";

        var closeBtn = document.createElement("button");
        closeBtn.type = "button";
        closeBtn.className = "btn-close btn-close-white";
        closeBtn.setAttribute("data-bs-dismiss", "toast");
        closeBtn.setAttribute("aria-label", "Đóng");

        header.appendChild(titleEl);
        header.appendChild(closeBtn);

        var body = document.createElement("div");
        body.className = "toast-body small bg-white";

        var msgEl = document.createElement("div");
        msgEl.textContent = data && data.message ? data.message : "";
        body.appendChild(msgEl);

        if (data && data.actionUrl && typeof data.actionUrl === "string" && data.actionUrl.startsWith("/")) {
            var linkWrap = document.createElement("div");
            linkWrap.className = "mt-2";
            var link = document.createElement("a");
            link.href = data.actionUrl;
            link.className = "btn btn-sm btn-outline-primary";
            link.textContent = "Xem chi tiết";
            linkWrap.appendChild(link);
            body.appendChild(linkWrap);
        }

        toastEl.appendChild(header);
        toastEl.appendChild(body);
        toastContainer.appendChild(toastEl);

        var toast = new bootstrap.Toast(toastEl, { delay: 7000 });
        toastEl.addEventListener("hidden.bs.toast", function () {
            toastEl.remove();
        });
        toast.show();
    }

    var connection = new signalR.HubConnectionBuilder()
        .withUrl("/hubs/trucklink")
        .withAutomaticReconnect()
        .build();

    connection.on("ReceiveNotification", function (data) {
        incrementUnreadBadge();
        showRealtimeToast(data);
    });

    connection.start().catch(function () {
        // Bỏ qua lỗi kết nối tạm thời khi chuyển trang
    });
})();
