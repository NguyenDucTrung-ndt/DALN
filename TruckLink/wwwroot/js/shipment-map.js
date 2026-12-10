(function () {
    "use strict";

    if (typeof L === "undefined") {
        return;
    }

    var MAP_BOUNDS = L.latLngBounds(L.latLng(-85, -180), L.latLng(85, 180));

    function createPinIcon(letter, cssClass) {
        return L.divIcon({
            className: "tl-map-divicon",
            html: '<div class="tl-map-pin ' + cssClass + '">' + letter + "</div>",
            iconSize: [30, 30],
            iconAnchor: [15, 15],
            popupAnchor: [0, -15]
        });
    }

    function haversineKm(lat1, lng1, lat2, lng2) {
        var toRad = function (deg) { return (deg * Math.PI) / 180; };
        var dLat = toRad(lat2 - lat1);
        var dLon = toRad(lng2 - lng1);
        var a = Math.sin(dLat / 2) * Math.sin(dLat / 2) +
            Math.cos(toRad(lat1)) * Math.cos(toRad(lat2)) *
            Math.sin(dLon / 2) * Math.sin(dLon / 2);
        var c = 2 * Math.atan2(Math.sqrt(a), Math.sqrt(1 - a));
        return Math.round(6371 * c * 10) / 10;
    }

    function parseCoord(val) {
        if (val === null || val === undefined || val === "") {
            return null;
        }
        var num = Number(String(val).replace(",", "."));
        return Number.isFinite(num) ? num : null;
    }

    function normalizeLatLng(map, latlng) {
        var wrapped = map.wrapLatLng(latlng);
        var lat = Math.max(-90, Math.min(90, wrapped.lat));
        var lng = Math.max(-180, Math.min(180, wrapped.lng));
        return L.latLng(lat, lng);
    }

    function addBaseLayers(map) {
        var esriStreets = L.tileLayer("https://server.arcgisonline.com/ArcGIS/rest/services/World_Street_Map/MapServer/tile/{z}/{y}/{x}", {
            maxZoom: 19,
            noWrap: true,
            attribution: "Tiles &copy; Esri &mdash; Source: Esri, OpenStreetMap contributors"
        });

        var esriImagery = L.tileLayer("https://server.arcgisonline.com/ArcGIS/rest/services/World_Imagery/MapServer/tile/{z}/{y}/{x}", {
            maxZoom: 19,
            noWrap: true,
            attribution: "Tiles &copy; Esri"
        });

        var openTopo = L.tileLayer("https://{s}.tile.opentopomap.org/{z}/{x}/{y}.png", {
            maxZoom: 17,
            noWrap: true,
            attribution: "&copy; OpenTopoMap &copy; OpenStreetMap contributors"
        });

        esriStreets.addTo(map);

        L.control.layers(
            {
                "Bản đồ đường phố (Esri)": esriStreets,
                "Ảnh vệ tinh (Esri)": esriImagery,
                "Bản đồ địa hình (OpenTopoMap)": openTopo
            },
            null,
            { position: "topright" }
        ).addTo(map);
    }

    function clearRouteLayers(map, state) {
        if (state.routeAbort) {
            state.routeAbort.abort();
            state.routeAbort = null;
        }
        if (Array.isArray(state.routeLayers)) {
            state.routeLayers.forEach(function (layer) {
                map.removeLayer(layer);
            });
        }
        state.routeLayers = [];
    }

    function drawGrabRoute(map, state, coords, isRoadRoute) {
        clearRouteLayers(map, state);
        if (isRoadRoute) {
            var outline = L.polyline(coords, {
                color: "#1e3a8a",
                weight: 7,
                opacity: 0.32,
                lineJoin: "round",
                lineCap: "round"
            }).addTo(map);

            var mainLine = L.polyline(coords, {
                color: "#2563eb",
                weight: 4,
                opacity: 0.95,
                lineJoin: "round",
                lineCap: "round"
            }).addTo(map);

            state.routeLayers = [outline, mainLine];
            return mainLine;
        }

        var dashed = L.polyline(coords, {
            color: "#1d4ed8",
            weight: 3,
            opacity: 0.75,
            dashArray: "7, 7"
        }).addTo(map);
        state.routeLayers = [dashed];
        return dashed;
    }

    function formatRouteLabel(res) {
        if (res.isRoadRoute) {
            return "Quãng đường thực tế: " + res.distanceKm + " km" + (res.durationText ? " • ~" + res.durationText : "");
        }
        return "Khoảng cách ước tính: ~" + res.distanceKm + " km";
    }

    function fetchAndDrawRoute(map, pLat, pLng, dLat, dLng, state, onResult) {
        clearRouteLayers(map, state);
        drawGrabRoute(map, state, [[pLat, pLng], [dLat, dLng]], false);

        var controller = typeof AbortController !== "undefined" ? new AbortController() : null;
        state.routeAbort = controller;

        var url = "/Map/Route?fromLat=" + encodeURIComponent(pLat.toFixed(6)) +
            "&fromLng=" + encodeURIComponent(pLng.toFixed(6)) +
            "&toLat=" + encodeURIComponent(dLat.toFixed(6)) +
            "&toLng=" + encodeURIComponent(dLng.toFixed(6));

        fetch(url, {
            credentials: "same-origin",
            signal: controller ? controller.signal : undefined
        })
            .then(function (res) { return res.ok ? res.json() : null; })
            .then(function (data) {
                if (controller && controller.signal.aborted) {
                    return;
                }

                if (data && data.ok && Array.isArray(data.coordinates) && data.coordinates.length >= 2) {
                    var line = drawGrabRoute(map, state, data.coordinates, Boolean(data.isRoadRoute));
                    onResult({
                        isRoadRoute: Boolean(data.isRoadRoute),
                        distanceKm: data.distanceKm,
                        durationMinutes: data.durationMinutes || null,
                        durationText: data.durationText || "",
                        bounds: line.getBounds()
                    });
                    return;
                }

                var fallbackKm = haversineKm(pLat, pLng, dLat, dLng);
                onResult({
                    isRoadRoute: false,
                    distanceKm: fallbackKm,
                    durationMinutes: null,
                    durationText: "",
                    bounds: L.latLngBounds([[pLat, pLng], [dLat, dLng]])
                });
            })
            .catch(function (err) {
                if (err && err.name === "AbortError") {
                    return;
                }
                var fallbackKm = haversineKm(pLat, pLng, dLat, dLng);
                onResult({
                    isRoadRoute: false,
                    distanceKm: fallbackKm,
                    durationMinutes: null,
                    durationText: "",
                    bounds: L.latLngBounds([[pLat, pLng], [dLat, dLng]])
                });
            });
    }

    // =========================================================================
    // 1. MAP PICKER (Create / Edit Shipment)
    // =========================================================================
    function initMapPicker(container) {
        var canvas = container.querySelector("[data-map-canvas]");
        if (!canvas) return;

        var pickupLatInput = document.getElementById("PickupLatitude");
        var pickupLngInput = document.getElementById("PickupLongitude");
        var pickupAddrInput = document.getElementById("PickupAddress");
        var pickupProvSelect = document.getElementById("PickupProvince");

        var deliveryLatInput = document.getElementById("DeliveryLatitude");
        var deliveryLngInput = document.getElementById("DeliveryLongitude");
        var deliveryAddrInput = document.getElementById("DeliveryAddress");
        var deliveryProvSelect = document.getElementById("DeliveryProvince");

        var distanceInput = document.getElementById("EstimatedDistanceKm");
        var durationInput = document.getElementById("EstimatedDurationMinutes");

        var statusEl = container.querySelector("[data-map-status]");
        var summaryEl = container.querySelector("[data-map-coords-summary]");
        var distanceBadge = container.querySelector("[data-map-distance]");
        var searchInput = container.querySelector("[data-map-search-input]");
        var searchBtn = container.querySelector("[data-map-search-btn]");
        var resultsEl = container.querySelector("[data-map-search-results]");
        var geolocateBtn = container.querySelector("[data-map-geolocate]");
        var geocodeAddrBtn = container.querySelector("[data-map-geocode-address]");
        var clearBtn = container.querySelector("[data-map-clear]");
        var modeButtons = container.querySelectorAll("[data-map-mode]");

        var activeMode = "pickup";
        var map = L.map(canvas, {
            scrollWheelZoom: true,
            minZoom: 4,
            worldCopyJump: true,
            maxBounds: MAP_BOUNDS,
            maxBoundsViscosity: 0.8
        }).setView([16.0471, 108.2068], 6);

        addBaseLayers(map);

        var markers = { pickup: null, delivery: null };
        var routeState = { routeLayers: [], routeAbort: null };

        function setStatus(msg, isError) {
            if (!statusEl) return;
            statusEl.textContent = msg || "";
            statusEl.className = "small mt-2 " + (isError ? "text-danger" : "text-secondary");
        }

        function setMode(mode) {
            activeMode = mode === "delivery" ? "delivery" : "pickup";
            modeButtons.forEach(function (btn) {
                var isActive = btn.getAttribute("data-map-mode") === activeMode;
                btn.classList.toggle("active", isActive);
                btn.classList.toggle("btn-primary", isActive && activeMode === "pickup");
                btn.classList.toggle("btn-success", isActive && activeMode === "delivery");
                btn.classList.toggle("btn-outline-secondary", !isActive);
                btn.setAttribute("aria-pressed", String(isActive));
            });
            setStatus(
                activeMode === "pickup"
                    ? "Đang chọn ĐIỂM LẤY HÀNG (A): bấm lên bản đồ, tìm địa điểm hoặc định vị GPS."
                    : "Đang chọn ĐIỂM GIAO HÀNG (B): bấm lên bản đồ hoặc tìm địa điểm để ghim.",
                false
            );
        }

        function getTargetFields(mode) {
            if (mode === "delivery") {
                return {
                    latInput: deliveryLatInput,
                    lngInput: deliveryLngInput,
                    addrInput: deliveryAddrInput,
                    provSelect: deliveryProvSelect,
                    label: "Điểm giao hàng (B)"
                };
            }
            return {
                latInput: pickupLatInput,
                lngInput: pickupLngInput,
                addrInput: pickupAddrInput,
                provSelect: pickupProvSelect,
                label: "Điểm lấy hàng (A)"
            };
        }

        function syncSummaryAndRoute(fitRouteBounds) {
            var pLat = parseCoord(pickupLatInput && pickupLatInput.value);
            var pLng = parseCoord(pickupLngInput && pickupLngInput.value);
            var dLat = parseCoord(deliveryLatInput && deliveryLatInput.value);
            var dLng = parseCoord(deliveryLngInput && deliveryLngInput.value);

            if (summaryEl) {
                var pText = (pLat !== null && pLng !== null)
                    ? ("A (Lấy): " + pLat.toFixed(6) + ", " + pLng.toFixed(6))
                    : "A (Lấy): Chưa ghim";
                var dText = (dLat !== null && dLng !== null)
                    ? ("B (Giao): " + dLat.toFixed(6) + ", " + dLng.toFixed(6))
                    : "B (Giao): Chưa ghim";
                summaryEl.textContent = pText + "  •  " + dText;
            }

            if (pLat !== null && pLng !== null && dLat !== null && dLng !== null) {
                if (distanceBadge) {
                    distanceBadge.textContent = "Đang tính quãng đường thực tế...";
                    distanceBadge.classList.remove("d-none");
                }

                fetchAndDrawRoute(map, pLat, pLng, dLat, dLng, routeState, function (res) {
                    if (distanceInput) {
                        distanceInput.value = res.distanceKm !== null && res.distanceKm !== undefined ? String(res.distanceKm) : "";
                    }
                    if (durationInput) {
                        durationInput.value = res.durationMinutes ? String(res.durationMinutes) : "";
                    }
                    if (distanceBadge) {
                        distanceBadge.textContent = formatRouteLabel(res);
                        distanceBadge.classList.remove("d-none");
                    }
                    if (fitRouteBounds && res.bounds) {
                        map.fitBounds(res.bounds, { padding: [45, 45], maxZoom: 14 });
                    }
                    document.dispatchEvent(new CustomEvent("tl:routeUpdated", { detail: res }));
                });
            } else {
                clearRouteLayers(map, routeState);
                if (distanceInput) distanceInput.value = "";
                if (durationInput) durationInput.value = "";
                if (distanceBadge) distanceBadge.classList.add("d-none");
                document.dispatchEvent(new CustomEvent("tl:routeUpdated", { detail: null }));
            }
        }

        function applyProvinceOption(selectEl, provinceName) {
            if (!selectEl || !provinceName) return;
            for (var i = 0; i < selectEl.options.length; i++) {
                if (selectEl.options[i].value === provinceName) {
                    selectEl.value = provinceName;
                    break;
                }
            }
        }

        function reverseGeocode(mode, lat, lng) {
            var target = getTargetFields(mode);
            setStatus("Đang tra cứu địa chỉ từ tọa độ đã chọn...", false);

            fetch("/Map/Reverse?lat=" + encodeURIComponent(lat.toFixed(6)) + "&lng=" + encodeURIComponent(lng.toFixed(6)), {
                credentials: "same-origin"
            })
                .then(function (res) { return res.ok ? res.json() : null; })
                .then(function (data) {
                    if (data && data.ok) {
                        if (target.provSelect && data.province) {
                            applyProvinceOption(target.provSelect, data.province);
                        }
                        if (target.addrInput && data.shortAddress) {
                            target.addrInput.value = data.shortAddress;
                        }
                        setStatus("Đã cập nhật " + target.label + ": " + (data.shortAddress || data.displayName || "đã lưu tọa độ."), false);
                    } else {
                        setStatus((data && data.message) || "Đã ghim tọa độ. Vui lòng kiểm tra lại ô địa chỉ chi tiết.", false);
                    }
                })
                .catch(function () {
                    setStatus("Đã ghim tọa độ (" + lat.toFixed(5) + ", " + lng.toFixed(5) + "). Vui lòng tự nhập địa chỉ chi tiết nếu cần.", false);
                });
        }

        function placeMarker(mode, rawLat, rawLng, options) {
            options = options || {};
            var norm = normalizeLatLng(map, L.latLng(rawLat, rawLng));
            var lat = norm.lat;
            var lng = norm.lng;

            var target = getTargetFields(mode);
            if (target.latInput) target.latInput.value = lat.toFixed(6);
            if (target.lngInput) target.lngInput.value = lng.toFixed(6);

            if (markers[mode]) {
                markers[mode].setLatLng([lat, lng]);
            } else {
                var icon = mode === "delivery"
                    ? createPinIcon("B", "tl-map-pin-b")
                    : createPinIcon("A", "tl-map-pin-a");

                var marker = L.marker([lat, lng], { icon: icon, draggable: true }).addTo(map);
                marker.bindPopup("<strong>" + target.label + "</strong><br/><span class='small'>Kéo thả ghim để tinh chỉnh vị trí</span>");
                marker.on("dragend", function (e) {
                    var pos = normalizeLatLng(map, e.target.getLatLng());
                    e.target.setLatLng(pos);
                    placeMarker(mode, pos.lat, pos.lng, { pan: false, fitRoute: false, skipReverse: false });
                });
                markers[mode] = marker;
            }

            if (options.pan !== false) {
                var zoomLevel = Math.max(map.getZoom(), options.zoom || 15);
                map.setView([lat, lng], zoomLevel);
            }

            if (!options.deferSync) {
                syncSummaryAndRoute(Boolean(options.fitRoute));
            }

            if (!options.skipReverse) {
                reverseGeocode(mode, lat, lng);
            }
        }

        function clearMarker(mode) {
            var target = getTargetFields(mode);
            if (target.latInput) target.latInput.value = "";
            if (target.lngInput) target.lngInput.value = "";
            if (markers[mode]) {
                map.removeLayer(markers[mode]);
                markers[mode] = null;
            }
            syncSummaryAndRoute(false);
            setStatus("Đã xóa ghim tọa độ cho " + target.label + ".", false);
        }

        function renderSearchResults(items) {
            if (!resultsEl) return;
            resultsEl.innerHTML = "";
            if (!items || items.length === 0) {
                resultsEl.classList.add("d-none");
                return;
            }

            resultsEl.classList.remove("d-none");
            items.forEach(function (item) {
                var btn = document.createElement("button");
                btn.type = "button";
                btn.className = "list-group-item list-group-item-action small py-2";
                btn.textContent = item.displayName || item.shortAddress;
                btn.addEventListener("click", function () {
                    var target = getTargetFields(activeMode);
                    placeMarker(activeMode, item.lat, item.lng, { zoom: 15, fitRoute: true, skipReverse: true });
                    if (target.provSelect && item.province) {
                        applyProvinceOption(target.provSelect, item.province);
                    }
                    if (target.addrInput && item.shortAddress) {
                        target.addrInput.value = item.shortAddress;
                    }
                    resultsEl.classList.add("d-none");
                    setStatus("Đã chọn vị trí cho " + target.label + ": " + (item.displayName || item.shortAddress), false);
                });
                resultsEl.appendChild(btn);
            });
        }

        function performSearch(query, autoPickFirst) {
            var q = (query || "").trim();
            if (q.length < 2) {
                setStatus("Vui lòng nhập ít nhất 2 ký tự để tìm kiếm địa điểm.", true);
                return;
            }

            setStatus("Đang tìm kiếm địa điểm \"" + q + "\"...", false);
            fetch("/Map/Search?q=" + encodeURIComponent(q), { credentials: "same-origin" })
                .then(function (res) { return res.ok ? res.json() : null; })
                .then(function (data) {
                    if (!data || !data.ok) {
                        renderSearchResults([]);
                        setStatus((data && data.message) || "Không tìm thấy kết quả phù hợp.", true);
                        return;
                    }

                    var items = data.items || [];
                    if (items.length === 0) {
                        renderSearchResults([]);
                        setStatus("Không tìm thấy địa điểm phù hợp. Bạn có thể bấm trực tiếp trên bản đồ để ghim.", true);
                        return;
                    }

                    if (autoPickFirst) {
                        var first = items[0];
                        placeMarker(activeMode, first.lat, first.lng, { zoom: 15, fitRoute: true, skipReverse: true });
                        var target = getTargetFields(activeMode);
                        if (target.provSelect && first.province) {
                            applyProvinceOption(target.provSelect, first.province);
                        }
                        renderSearchResults([]);
                        setStatus("Đã ghim vị trí ước tính cho " + target.label + " (kéo thả ghim nếu cần chỉnh lại).", false);
                    } else {
                        renderSearchResults(items);
                        setStatus("Tìm thấy " + items.length + " kết quả. Bấm vào một địa điểm bên dưới để ghim.", false);
                    }
                })
                .catch(function () {
                    setStatus("Không thể kết nối dịch vụ tìm kiếm bản đồ lúc này.", true);
                });
        }

        // Khởi tạo ghim có sẵn nếu đang Edit hoặc postback form
        var initPLat = parseCoord(pickupLatInput && pickupLatInput.value);
        var initPLng = parseCoord(pickupLngInput && pickupLngInput.value);
        var initDLat = parseCoord(deliveryLatInput && deliveryLatInput.value);
        var initDLng = parseCoord(deliveryLngInput && deliveryLngInput.value);

        var initBounds = [];
        if (initPLat !== null && initPLng !== null) {
            placeMarker("pickup", initPLat, initPLng, { pan: false, deferSync: true, skipReverse: true });
            initBounds.push([initPLat, initPLng]);
        }
        if (initDLat !== null && initDLng !== null) {
            placeMarker("delivery", initDLat, initDLng, { pan: false, deferSync: true, skipReverse: true });
            initBounds.push([initDLat, initDLng]);
        }

        syncSummaryAndRoute(initBounds.length === 2);
        if (initBounds.length === 1) {
            map.setView(initBounds[0], 14);
        }

        setMode("pickup");

        map.on("click", function (e) {
            if (resultsEl) resultsEl.classList.add("d-none");
            var norm = normalizeLatLng(map, e.latlng);
            placeMarker(activeMode, norm.lat, norm.lng, { pan: false, fitRoute: true, skipReverse: false });
        });

        modeButtons.forEach(function (btn) {
            btn.addEventListener("click", function () {
                setMode(btn.getAttribute("data-map-mode"));
            });
        });

        if (searchBtn && searchInput) {
            searchBtn.addEventListener("click", function () {
                performSearch(searchInput.value, false);
            });
            searchInput.addEventListener("keydown", function (e) {
                if (e.key === "Enter") {
                    e.preventDefault();
                    performSearch(searchInput.value, false);
                }
            });
        }

        if (geocodeAddrBtn) {
            geocodeAddrBtn.addEventListener("click", function () {
                var target = getTargetFields(activeMode);
                var addr = target.addrInput ? target.addrInput.value.trim() : "";
                var prov = target.provSelect ? target.provSelect.value.trim() : "";
                var query = [addr, prov].filter(Boolean).join(", ");
                if (!query) {
                    setStatus("Vui lòng nhập địa chỉ hoặc chọn tỉnh/thành trước.", true);
                    return;
                }
                performSearch(query, true);
            });
        }

        if (geolocateBtn) {
            geolocateBtn.addEventListener("click", function () {
                if (!navigator.geolocation) {
                    setStatus("Trình duyệt không hỗ trợ định vị GPS.", true);
                    return;
                }

                setStatus("Đang lấy vị trí hiện tại từ thiết bị của bạn...", false);
                navigator.geolocation.getCurrentPosition(
                    function (pos) {
                        placeMarker(activeMode, pos.coords.latitude, pos.coords.longitude, { zoom: 16, fitRoute: true, skipReverse: false });
                    },
                    function (err) {
                        var msg = "Không lấy được vị trí GPS.";
                        if (err && err.code === 1) {
                            msg = "Bạn chưa cấp quyền truy cập vị trí trên trình duyệt (hoặc chưa bật Location trong Windows). Bạn vẫn có thể tìm kiếm hoặc bấm trực tiếp lên bản đồ.";
                        } else if (err && err.code === 3) {
                            msg = "Hết thời gian chờ tín hiệu GPS. Bạn có thể tìm kiếm hoặc bấm trực tiếp lên bản đồ.";
                        }
                        setStatus(msg, true);
                    },
                    { enableHighAccuracy: true, timeout: 10000, maximumAge: 60000 }
                );
            });
        }

        if (clearBtn) {
            clearBtn.addEventListener("click", function () {
                clearMarker(activeMode);
            });
        }
    }

    // =========================================================================
    // 2. ROUTE VIEWER (Details Pages)
    // =========================================================================
    function initRouteViewer(container) {
        var pLat = parseCoord(container.getAttribute("data-pickup-lat"));
        var pLng = parseCoord(container.getAttribute("data-pickup-lng"));
        var pLabel = container.getAttribute("data-pickup-label") || "Điểm lấy hàng";

        var dLat = parseCoord(container.getAttribute("data-delivery-lat"));
        var dLng = parseCoord(container.getAttribute("data-delivery-lng"));
        var dLabel = container.getAttribute("data-delivery-label") || "Điểm giao hàng";

        var hasPickup = pLat !== null && pLng !== null;
        var hasDelivery = dLat !== null && dLng !== null;
        if (!hasPickup && !hasDelivery) {
            return;
        }

        var map = L.map(container, {
            scrollWheelZoom: false,
            minZoom: 4,
            worldCopyJump: true,
            maxBounds: MAP_BOUNDS,
            maxBoundsViscosity: 0.8
        }).setView([16.0471, 108.2068], 6);

        addBaseLayers(map);

        var points = [];
        if (hasPickup) {
            L.marker([pLat, pLng], { icon: createPinIcon("A", "tl-map-pin-a") })
                .addTo(map)
                .bindPopup("<strong>Điểm lấy hàng (A)</strong><br/>" + escapeHtml(pLabel));
            points.push([pLat, pLng]);
        }

        if (hasDelivery) {
            L.marker([dLat, dLng], { icon: createPinIcon("B", "tl-map-pin-b") })
                .addTo(map)
                .bindPopup("<strong>Điểm giao hàng (B)</strong><br/>" + escapeHtml(dLabel));
            points.push([dLat, dLng]);
        }

        if (points.length === 2) {
            var card = container.closest(".tl-card");
            var badge = card ? card.querySelector("[data-route-summary]") : null;
            var routeState = { routeLayers: [], routeAbort: null };

            map.fitBounds(points, { padding: [45, 45], maxZoom: 14 });
            fetchAndDrawRoute(map, pLat, pLng, dLat, dLng, routeState, function (res) {
                if (badge) {
                    badge.textContent = formatRouteLabel(res);
                    badge.classList.remove("d-none");
                }
                if (res.bounds) {
                    map.fitBounds(res.bounds, { padding: [45, 45], maxZoom: 14 });
                }
            });
        } else if (points.length === 1) {
            map.setView(points[0], 14);
        }
    }

    function escapeHtml(str) {
        return String(str || "")
            .replace(/&/g, "&amp;")
            .replace(/</g, "&lt;")
            .replace(/>/g, "&gt;")
            .replace(/"/g, "&quot;");
    }

    function initPriceEstimator() {
        var vehicleTypeEl = document.getElementById("vehicle-type-select");
        var bodyTypeEl = document.getElementById("RequiredBodyTypeId");
        var payloadEl = document.getElementById("MinPayloadTons");
        var distanceEl = document.getElementById("EstimatedDistanceKm");
        var offeredPriceEl = document.getElementById("OfferedPrice");
        var quoteBox = document.getElementById("tl-quote-box");
        var quoteText = document.getElementById("tl-quote-text");
        var applyBtn = document.getElementById("tl-apply-quote-btn");

        if (!vehicleTypeEl || !payloadEl || !quoteBox || !quoteText) {
            return;
        }

        var lastEstimated = 0;

        function refreshQuote() {
            var vt = parseInt(vehicleTypeEl.value || "0", 10);
            var payload = parseCoord(payloadEl.value);
            if (!vt || !payload || payload <= 0) {
                quoteBox.classList.add("d-none");
                return;
            }

            var bt = bodyTypeEl && bodyTypeEl.value ? parseInt(bodyTypeEl.value, 10) : "";
            var km = distanceEl ? parseCoord(distanceEl.value) : null;

            var url = "/Map/EstimatePrice?vehicleTypeId=" + encodeURIComponent(vt) +
                (bt ? "&bodyTypeId=" + encodeURIComponent(bt) : "") +
                "&minPayloadTons=" + encodeURIComponent(payload) +
                (km !== null && km > 0 ? "&distanceKm=" + encodeURIComponent(km) : "");

            fetch(url, { credentials: "same-origin" })
                .then(function (r) { return r.ok ? r.json() : null; })
                .then(function (d) {
                    if (d && d.ok && d.hasRule && d.estimatedPrice > 0) {
                        lastEstimated = d.estimatedPrice;
                        var kmLabel = km !== null && km > 0 ? (" (" + km + " km)") : " (ước tính nội vùng)";
                        quoteText.textContent = "Giá gợi ý" + kmLabel + ": " + Number(d.estimatedPrice).toLocaleString("vi-VN") + " VNĐ";
                        quoteBox.classList.remove("d-none");
                    } else {
                        quoteBox.classList.add("d-none");
                    }
                })
                .catch(function () {
                    quoteBox.classList.add("d-none");
                });
        }

        [vehicleTypeEl, bodyTypeEl, payloadEl].forEach(function (el) {
            if (el) {
                el.addEventListener("change", refreshQuote);
                el.addEventListener("input", refreshQuote);
            }
        });
        document.addEventListener("tl:routeUpdated", refreshQuote);

        if (applyBtn && offeredPriceEl) {
            applyBtn.addEventListener("click", function () {
                if (lastEstimated > 0) {
                    offeredPriceEl.value = String(lastEstimated);
                }
            });
        }

        refreshQuote();
    }

    document.addEventListener("DOMContentLoaded", function () {
        document.querySelectorAll("[data-tl-map-picker]").forEach(initMapPicker);
        document.querySelectorAll("[data-tl-route-map]").forEach(initRouteViewer);
        initPriceEstimator();
    });
})();
