(function ($) {
    "use strict";
    const root = $("#increaseDecreasePage");
    if (!root.length) return;

    const id = $("#HDFBarAvordUserID").val();
    const year = parseInt($("#HDFYear").val(), 10);
    const esc = value => $("<div/>").text(value == null ? "" : value).html();
    const fmt = value => Number(value || 0) === 0 ? "" : Number(value).toLocaleString("fa-IR", { maximumFractionDigits: 2 });
    const money = value => Number(value || 0) === 0 ? "" : Number(value).toLocaleString("fa-IR", { maximumFractionDigits: 0 });
    const parseNumber = value => {
        const normalized = String(value == null ? "" : value)
            .replace(/[۰-۹]/g, d => "۰۱۲۳۴۵۶۷۸۹".indexOf(d))
            .replace(/,/g, "").replace(/٬/g, "").replace("٫", ".");
        return normalized.trim() === "" ? null : Number(normalized);
    };
    const faDigits = value => String(value == null ? "" : value).replace(/[0-9]/g, digit => "۰۱۲۳۴۵۶۷۸۹"[Number(digit)]);
    let currentResult = null;
    let vahedCache = {};
    let focusNewRizmetre = false;
    const savingRows = new WeakSet();

    if (!id) {
        $("#increaseDecreaseMessage").text("ابتدا صورت‌وضعیت موردنظر را انتخاب کنید.");
        return;
    }

    function request(url, data, done) {
        $.ajax({
            type: "POST", url, data: JSON.stringify(data),
            contentType: "application/json; charset=utf-8", dataType: "json"
        }).done(done).fail(function (xhr) {
            toastr.error(xhr.responseJSON?.message || "انجام عملیات با خطا مواجه شد.", "خطا");
        });
    }

    function reloadData(openItemCode, focusNew, afterRender) {
        focusNewRizmetre = !!focusNew;
        $.get("/IncreaseDecrease/GetData", { barAvordUserId: id }).done(function (result) {
            if (!result || !result.success) {
                $("#increaseDecreaseMessage").text(result?.message || "اطلاعاتی یافت نشد.");
                return;
            }
            currentResult = result;
            render(result, openItemCode);
            if (typeof afterRender === "function") afterRender();
        }).fail(function (xhr) {
            $("#increaseDecreaseMessage").text(xhr.responseJSON?.message || "خطا در دریافت اطلاعات افزایش و کاهش.");
        });
    }

    function renderRizmetre(riz, item, fehrest, code) {
        const isStar = !!item.isUserStar;
        const idValue = riz.id || "";
        return '<tr class="riz-detail-row" data-riz-id="' + esc(idValue) + '" data-star="' + isStar + '">' +
            '<td class="num">' + esc(faDigits(riz.shomareh ?? "")) + '</td>' +
            '<td>' + esc(riz.sharh) + '</td>' +
            '<td class="num">' + fmt(riz.tedad) + '</td><td class="num">' + fmt(riz.tool) + '</td>' +
            '<td class="num">' + fmt(riz.arz) + '</td><td class="num">' + fmt(riz.ertefa) + '</td>' +
            '<td class="num">' + fmt(riz.vazn) + '</td><td class="num">' + fmt(riz.meghdarJoz) + '</td>' +
            '<td>' + esc(riz.des) + '</td>' +
            (currentResult.canEdit ? '<td class="num"><button type="button" class="btn btn-sm btn-outline-danger id-delete-riz" title="حذف ریزمتره" aria-label="حذف ریزمتره"><i class="fa fa-trash" aria-hidden="true"></i></button></td>' : '<td></td>') +
            '</tr>';
    }

    function syncRizmetreColumnWidths() {
        root.find(".rizmetre-detail-table").each(function () {
            const $nested = $(this);
            const $detailRow = $nested.closest("tr.rizmetre-row");
            const itemKey = String($detailRow.data("rizmetre"));
            // Measure the exact item row belonging to this detail table, not a shared header.
            const $itemRow = root.find(".item-row").filter(function () {
                return String($(this).data("item-key")) === itemKey;
            }).first();
            if (!$itemRow.length) return;

            const itemWidths = [];
            $itemRow.children("td").each(function () {
                itemWidths.push($(this).outerWidth());
            });
            if (itemWidths.length < 2 || itemWidths.some(width => !width || !Number.isFinite(width))) return;

            const availableWidth = $nested.parent().innerWidth();
            if (!availableWidth || !Number.isFinite(availableWidth)) return;

            const numberWidth = itemWidths[0];
            const descriptionWidth = itemWidths[1];
            const measureIndexes = [2, 3, 4, 5, 6, 7];
            const validMeasureWidths = measureIndexes.map(index => itemWidths[index]).filter(width => width > 0);
            if (!validMeasureWidths.length) return;
            const measureSource = validMeasureWidths.reduce((sum, width) => sum + width, 0) / validMeasureWidths.length;
            const measureWidth = Math.max(50, measureSource * 1.06);
            const operationWidth = 72;
            const explanationWidth = Math.max(90, availableWidth - numberWidth - descriptionWidth -
                (measureWidth * 6) - operationWidth);
            const widths = [numberWidth, descriptionWidth, measureWidth, measureWidth,
                measureWidth, measureWidth, measureWidth, measureWidth, explanationWidth, operationWidth];

            // Keep the nested table within the available viewport width to prevent
            // opening a detail row from introducing a horizontal scrollbar.
            const totalWidth = widths.reduce((sum, width) => sum + width, 0);
            const scale = totalWidth > availableWidth ? availableWidth / totalWidth : 1;
            $nested.css({
                "table-layout": "fixed",
                "width": "100%",
                "max-width": "100%"
            });
            $nested.find("colgroup col").each(function (index) {
                if (widths[index] != null) $(this).css("width", (widths[index] * scale) + "px");
            });
        });
    }

    function applyNonZeroValuesFilter() {
        const onlyExecutedChapters = root.find("#chkIncreaseDecreaseExecutedChapters").is(":checked");
        const onlyCalculatedItems = root.find("#chkIncreaseDecreaseCalculatedItems").is(":checked");

        root.find(".chapter-row").each(function () {
            const $chapter = $(this);
            const key = String($chapter.data("target"));
            const hasExecutionAmount = String($chapter.attr("data-has-execution-amount")) === "true";
            const chapterVisible = !onlyExecutedChapters || hasExecutionAmount;
            const expanded = String($chapter.attr("data-expanded")) === "true";

            $chapter.toggle(chapterVisible);
            root.find('.item-header-row[data-parent="' + key + '"]').toggle(chapterVisible && expanded);
            root.find('.id-new-star-row[data-parent="' + key + '"]').toggle(chapterVisible && expanded && !onlyCalculatedItems);

            root.find('.item-row[data-parent="' + key + '"]').each(function () {
                const $item = $(this);
                const hasCalculatedAmount = String($item.attr("data-has-calculated-amount")) === "true";
                const visible = chapterVisible && expanded && (!onlyCalculatedItems || hasCalculatedAmount);
                $item.toggle(visible).removeClass("item-expanded");
                root.find('.rizmetre-row[data-rizmetre="' + $item.data("item-key") + '"]').hide();
            });
        });
    }

    function render(result, openItemCode) {
        $("#spanProjectTitle").text((result.sooratName || "سند") + " - " + (result.contractName || "قرارداد"));
        let html = "";
        let chapterIndex = 0;

        (result.fehrests || []).forEach(function (fehrest, fehrestIndex) {
            html += '<tr class="fehrest-summary-head"><th>ردیف</th><th>نام دفترچه فهرست بها</th><th>مبلغ برآوردی</th><th>اجرا شده + تجهیز</th><th>قیمت جدید</th><th>درصد جدید</th><th>افزایش یافته + قیمت جدید</th><th>درصد افزایش</th><th>کاهش یافته</th><th>درصد کاهش</th><th></th></tr>';
            html += '<tr class="fehrest-row"><td class="num">' + faDigits(fehrestIndex + 1) + '</td><td>' + esc(fehrest.name) + '</td><td class="num">' + money(fehrest.p) + '</td><td class="num">' + money(fehrest.q) + '</td><td class="num">' + money(fehrest.r) + '</td><td class="num">' + fmt(fehrest.s) + '%</td><td class="num">' + money(fehrest.w) + '</td><td class="num">' + fmt(fehrest.x) + '%</td><td class="num">' + money(fehrest.y) + '</td><td class="num">' + fmt(fehrest.z) + '%</td><td></td></tr>';
            html += '<tr class="chapter-summary-head"><th>شماره فصل</th><th>عنوان فصل</th><th>جمع برآورد شده</th><th>اجرا شده <label class="id-filter-label"><input type="checkbox" id="chkIncreaseDecreaseExecutedChapters"> فقط دارای مبلغ</label></th><th>کارهای جدید</th><th>درصد جدید</th><th>افزایش یافته</th><th>درصد افزایش</th><th>جمع کاهش یافته</th><th>درصد کاهش</th><th></th></tr>';

            (fehrest.chapters || []).forEach(function (chapter) {
                const key = "id-chapter-" + chapterIndex++;
                const chapterHasExecutionAmount = Number(chapter.i || 0) !== 0;
                html += '<tr class="chapter-row" data-target="' + key + '" data-expanded="true" data-has-execution-amount="' + chapterHasExecutionAmount + '"><td class="num">' + esc(chapter.code) + '</td><td>' + esc(chapter.name) + '</td><td class="num">' + money(chapter.h) + '</td><td class="num">' + money(chapter.i) + '</td><td class="num">' + money(chapter.j) + '</td><td class="num">' + fmt(chapter.k) + '%</td><td class="num">' + money(chapter.l) + '</td><td class="num">' + fmt(chapter.m) + '%</td><td class="num">' + money(chapter.n) + '</td><td class="num">' + fmt(chapter.o) + '%</td><td></td></tr>';
                html += '<tr class="item-header-row" data-parent="' + key + '"><th>ردیف</th><th>شرح کامل</th><th>واحد</th><th>شماره آیتم</th><th>مقدار اولیه منضم به پیمان</th><th>مقدار محاسبه شده تا پایان کار <label class="id-filter-label"><input type="checkbox" id="chkIncreaseDecreaseCalculatedItems"> فقط دارای مقدار</label></th><th>مقادیر افزایش یافته</th><th>مقادیر کاهش یافته</th><th>قیمت واحد پایه منضم به پیمان</th><th>مبلغ افزایش یافته</th><th>مبلغ کاهش یافته</th></tr>';

                let itemIndex = 0;
                (chapter.items || []).forEach(function (item) {
                    itemIndex++;
                    const itemKey = key + "-item-" + itemIndex;
                    const itemHasCalculatedAmount = Number(item.b || 0) !== 0;
                    const itemAttrs = ' data-parent="' + key + '" data-item-key="' + itemKey + '" data-number="' + esc(item.number) + '" data-star-id="' + esc(item.starId || "") + '" data-fb-id="' + esc(item.fbId || "") + '" data-noe-fb="' + esc(fehrest.noeFB) + '" data-has-calculated-amount="' + itemHasCalculatedAmount + '"';
                    html += '<tr class="item-row ' + (item.isStar ? "star-row " : "") + '"' + itemAttrs + '>' +
                        '<td class="num">' + faDigits(itemIndex) + '</td><td>' + esc(item.description) + (item.isUserStar ? ' <small>(آیتم ستاره‌دار)</small>' : '') + '</td><td class="num">' + esc(item.unit) + '</td><td class="num">' + esc(faDigits(item.number)) + '</td>' +
                        '<td class="num">' + fmt(item.a) + '</td><td class="num">' + fmt(item.b) + '</td><td class="num">' + fmt(item.c) + '</td><td class="num">' + fmt(item.d) + '</td><td class="num">' + money(item.e) + '</td><td class="num">' + money(item.f) + '</td><td class="num">' + money(item.g) + '</td></tr>';

                    const riz = item.rizMetre || [];
                    html += '<tr class="rizmetre-row" data-chapter="' + key + '" data-rizmetre="' + itemKey + '" style="display:none"><td colspan="11"><div class="rizmetre-detail-wrap"><table class="rizmetre-detail-table"><colgroup><col><col><col><col><col><col><col><col><col><col></colgroup><thead><tr><th>شماره</th><th>شرح ریزمتره</th><th>تعداد</th><th>طول</th><th>عرض</th><th>ارتفاع</th><th>وزن</th><th>مقدار جزء</th><th>توضیحات</th>' + (result.canEdit ? '<th>عملیات</th>' : '<th></th>') + '</tr></thead><tbody>';
                    riz.forEach(rm => { html += renderRizmetre(rm, item, fehrest, chapter.code); });
                    if (result.canEdit) {
                        html += '<tr class="riz-input-row" data-star="' + !!item.isUserStar + '"><td></td><td><input class="form-control form-control-sm id-riz-sharh" placeholder="شرح ریزمتره"></td><td><input class="form-control form-control-sm id-riz-tedad" placeholder="تعداد"></td><td><input class="form-control form-control-sm id-riz-tool" placeholder="طول"></td><td><input class="form-control form-control-sm id-riz-arz" placeholder="عرض"></td><td><input class="form-control form-control-sm id-riz-ertefa" placeholder="ارتفاع"></td><td><input class="form-control form-control-sm id-riz-vazn" placeholder="وزن"></td><td></td><td><input class="form-control form-control-sm id-riz-des" placeholder="توضیحات"></td><td><button type="button" class="btn btn-sm btn-success id-save-riz">ثبت</button></td></tr>';
                    }
                    html += '</tbody></table></div></td></tr>';
                });

                if (result.canEdit) {
                    html += '<tr class="id-new-star-row" data-parent="' + key + '" data-noe-fb="' + esc(fehrest.noeFB) + '" data-code="' + esc(chapter.code) + '">' +
                        '<td>+</td>' +
                        '<td><input class="form-control form-control-sm id-star-title" placeholder="شرح آیتم"></td>' +
                        '<td><select class="form-control form-control-sm id-star-unit"><option value="">انتخاب واحد</option></select></td>' +
                        '<td><input class="form-control form-control-sm id-star-number" placeholder="شماره آیتم" maxlength="6" inputmode="numeric"></td>' +
                        '<td colspan="3"></td>' +
                        '<td class="id-star-equipment-cell"><label><input type="checkbox" class="id-star-equipment"> خرید تجهیزات</label></td>' +
                        '<td><input class="form-control form-control-sm id-star-price" placeholder="بهای واحد"></td>' +
                        '<td><input class="form-control form-control-sm id-star-coef" placeholder="ضریب آیتم (اختیاری)"></td>' +
                        '<td><button type="button" class="btn btn-sm btn-success id-save-star">ثبت آیتم ستاره‌دار</button></td></tr>';
                }
            });
        });

        if (!html) {
            $("#increaseDecreaseMessage").text("برای این صورت‌وضعیت اطلاعاتی جهت نمایش وجود ندارد.");
            return;
        }
        $("#increaseDecreaseBody").html(html);
        $("#increaseDecreaseMessage").hide();
        $("#increaseDecreaseWrap").show();
        root.find("#chkIncreaseDecreaseExecutedChapters, #chkIncreaseDecreaseCalculatedItems").prop("checked", false);
        applyNonZeroValuesFilter();
        root.off("change.increaseDecrease", "#chkIncreaseDecreaseExecutedChapters, #chkIncreaseDecreaseCalculatedItems")
            .on("change.increaseDecrease", "#chkIncreaseDecreaseExecutedChapters, #chkIncreaseDecreaseCalculatedItems", applyNonZeroValuesFilter);

        root.off("click.increaseDecrease", ".chapter-row").on("click.increaseDecrease", ".chapter-row", function () {
            const key = $(this).data("target");
            const opening = String($(this).attr("data-expanded")) !== "true";
            $(this).attr("data-expanded", String(opening));
            root.find('[data-parent="' + key + '"]').toggle(opening);
            if (!opening) {
                root.find('[data-parent="' + key + '"].item-row').removeClass("item-expanded");
                root.find('[data-chapter="' + key + '"]').hide();
            }
            applyNonZeroValuesFilter();
            if (opening) loadUnitsForChapter(key);
        });

        root.off("click.increaseDecrease", ".item-row").on("click.increaseDecrease", ".item-row", function (e) {
            if ($(e.target).is("input,button,select,i")) return;
            const itemKey = $(this).data("item-key");
            const detailRow = root.find('[data-rizmetre="' + itemKey + '"]');
            const opening = !detailRow.is(":visible");
            root.find(".rizmetre-row").not(detailRow).hide();
            root.find(".item-row").not(this).removeClass("item-expanded");
            detailRow.toggle(opening);
            $(this).toggleClass("item-expanded", opening);
            if (opening) {
                // Wait until the detail row is visible and the browser has calculated
                // the parent table layout before measuring and applying column widths.
                requestAnimationFrame(function () {
                    requestAnimationFrame(syncRizmetreColumnWidths);
                });
            }
        });

        if (openItemCode) {
            const $item = root.find('.item-row').filter(function () { return $(this).data("number") === openItemCode; }).first();
            if ($item.length) {
                const chapterKey = $item.data("parent");
                root.find('.chapter-row[data-target="' + chapterKey + '"]').trigger("click");
                $item.trigger("click");
                if (focusNewRizmetre) {
                    const itemKey = $item.data("item-key");
                    root.find('[data-rizmetre="' + itemKey + '"] .riz-input-row .id-riz-sharh').trigger("focus");
                    focusNewRizmetre = false;
                }
            }
        }
    }

    function loadUnitsForChapter(key) {
        const $row = root.find('.id-new-star-row[data-parent="' + key + '"]');
        if (!$row.length) return;
        const noeFB = parseInt($row.data("noe-fb"), 10);
        if (vahedCache[noeFB]) {
            fillUnits($row.find(".id-star-unit"), vahedCache[noeFB]);
            return;
        }
        request("/BaseInfo/GetFosoulForSooratVaziat", {
            NoeFBId: noeFB, Year: year, BarAvordUserId: id, Code: ""
        }, function (response) {
            vahedCache[noeFB] = response.lstVaheds || [];
            fillUnits($row.find(".id-star-unit"), vahedCache[noeFB]);
        });
    }

    function fillUnits($select, units) {
        $select.empty().append('<option value="">انتخاب واحد</option>');
        units.forEach(x => $select.append('<option value="' + x.id + '">' + esc(x.name) + '</option>'));
    }

    function readRizInputs($row) {
        const value = selector => {
            const raw = $row.find(selector).val();
            if (raw == null || String(raw).trim() === "") return null;
            const normalized = String(raw).replace(/[۰-۹]/g, d => "۰۱۲۳۴۵۶۷۸۹".indexOf(d)).replace(/,/g, "").replace(/٬/g, "").replace("٫", ".");
            const number = Number(normalized);
            return Number.isFinite(number) ? number : null;
        };
        return {
            Sharh: $row.find(".id-riz-sharh").val() || "",
            Tedad: value(".id-riz-tedad"), Tool: value(".id-riz-tool"),
            Arz: value(".id-riz-arz"), Ertefa: value(".id-riz-ertefa"),
            Vazn: value(".id-riz-vazn"), Des: $row.find(".id-riz-des").val() || ""
        };
    }

    root.on("click", ".id-save-star", function () {
        const $row = $(this).closest(".id-new-star-row");
        const number = ($row.find(".id-star-number").val() || "").trim();
        const title = ($row.find(".id-star-title").val() || "").trim();
        const price = parseNumber($row.find(".id-star-price").val());
        const unit = parseInt($row.find(".id-star-unit").val(), 10);
        const coefficientRaw = $row.find(".id-star-coef").val();
        const coefficient = parseNumber(coefficientRaw);
        if (!/^\d{6}$/.test(number) || !number.startsWith(String($row.data("code"))) || !title || !unit || !Number.isFinite(price) || price <= 0) {
            toastr.warning("شماره شش‌رقمی با کد فصل، شرح، واحد و بهای واحد معتبر را وارد کنید.", "بررسی اطلاعات");
            return;
        }
        request("/ItemFBStar/SaveItemFBStar", {
            BaravordId: id, FBShomareh: number, Sharh: title, VahedId: unit,
            BahayeVahed: price, KharidTajhizat: $row.find(".id-star-equipment").is(":checked"),
            ItemZaribStar: coefficient,
            NoeFBId: parseInt($row.data("noe-fb"), 10), Year: year
        }, function (response) {
            if (response === "OK") {
                toastr.success("آیتم ستاره‌دار ثبت شد.", "موفق");
                reloadData(number);
            } else if (response === "repeat") toastr.info("شماره آیتم تکراری است.", "اطلاع");
            else toastr.error(response === "READONLY" ? "این صورت‌وضعیت قفل شده است." : "ثبت آیتم انجام نشد.");
        });
    });

    root.on("click", ".id-save-riz", function () {
        const $detail = $(this).closest(".rizmetre-row");
        const $item = root.find('.item-row[data-item-key="' + $detail.data("rizmetre") + '"]');
        const $input = $(this).closest("tr");
        const values = readRizInputs($input);
        if (!values.Sharh.trim()) {
            toastr.warning("شرح ریزمتره را وارد کنید.");
            return;
        }
        const isStar = $input.data("star") === true || String($input.data("star")) === "true";
        const noeFB = parseInt($item.data("noe-fb"), 10);
        if (isStar) {
            request("/ItemFBStar/ConfirmRizMetreItemFBStar", {
                ...values, Shomareh: String($item.data("number")), Year: year,
                BarAvordUserId: id, NoeFBId: noeFB
            }, function (response) {
                if (String(response).startsWith("OK")) { toastr.success("ریزمتره ثبت شد."); reloadData(String($item.data("number")), true); }
                else toastr.error(response === "READONLY" ? "این صورت‌وضعیت قفل شده است." : "ثبت ریزمتره انجام نشد.");
            });
        } else {
            request("/RizMetreUserFromShowBarAvord/ConfirmRizMetreUsersFromShowBarAvord", {
                ...values, Shomareh: String($item.data("number")), Year: year,
                BarAvordUserId: id, NoeFBId: noeFB
            }, function (response) {
                if (String(response).startsWith("OK")) { toastr.success("ریزمتره ثبت شد."); reloadData(String($item.data("number")), true); }
                else toastr.error(response === "READONLY" ? "این صورت‌وضعیت قفل شده است." : "ثبت ریزمتره انجام نشد.");
            });
        }
    });

    root.on("click", ".id-delete-riz", function () {
        const $tr = $(this).closest("tr");
        const $detail = $(this).closest(".rizmetre-row");
        const $item = root.find('.item-row[data-item-key="' + $detail.data("rizmetre") + '"]');
        const star = String($tr.data("star")) === "true";
        const payload = {
            Id: $tr.data("riz-id"), Year: year,
            NoeFBId: parseInt($item.data("noe-fb"), 10),
            BarAvordUserId: id, BarAvordId: id,
            FBShomareh: String($item.data("number"))
        };
        if (!payload.Id || !confirm("این ریزمتره حذف شود؟")) return;
        request(star ? "/ItemFBStar/DeleteRizMetreStar" : "/RizMetreUserFromShowBarAvord/DeleteRizMetre", payload, function (response) {
            if (String(response).startsWith("OK")) { toastr.success("ریزمتره حذف شد."); reloadData(String($item.data("number"))); }
            else toastr.error(response === "READONLY" ? "این صورت‌وضعیت قفل شده است." : "حذف ریزمتره انجام نشد.");
        });
    });

    function buildUpdatePayload($tr) {
        const $detail = $tr.closest(".rizmetre-row");
        const $item = root.find('.item-row[data-item-key="' + $detail.data("rizmetre") + '"]');
        const star = String($tr.data("star")) === "true";
        const read = name => $tr.find(".id-edit-" + name).val() || "";
        const number = name => parseNumber(read(name));
        return {
            url: star ? "/ItemFBStar/UpdateRizMetreItemStarFrmShowBarAvord" : "/RizMetreUserFromShowBarAvord/UpdateRizMetreUsersFrmShowBarAvord",
            itemCode: String($item.data("number")),
            payload: {
                Id: $tr.data("riz-id"), Year: year,
                NoeFB: parseInt($item.data("noe-fb"), 10),
                NoeFBId: parseInt($item.data("noe-fb"), 10),
                Sharh: read("sharh"),
                Tedad: number("tedad"), Tool: number("tool"), Arz: number("arz"),
                Ertefa: number("ertefa"), Vazn: number("vazn"), Des: read("des"),
                Code: String($item.data("number")).substring(0, 2),
                BarAvordUserId: id, LevelNumber: 1, FBId: $item.data("fb-id")
            }
        };
    }

    function startEditRizmetre($tr) {
        if (!currentResult.canEdit || $tr.hasClass("editing")) return;
        $tr.addClass("editing");
        const cells = $tr.children("td");
        const fields = [1, 2, 3, 4, 5, 6, 8];
        const vals = fields.map(i => cells.eq(i).text().trim());
        const names = ["sharh", "tedad", "tool", "arz", "ertefa", "vazn", "des"];
        fields.forEach((cellIndex, i) => cells.eq(cellIndex).html('<input autocomplete="off" class="form-control form-control-sm id-edit-' + names[i] + '" value="' + esc(vals[i]) + '">'));
        const $actions = $('<div class="rizmetre-edit-actions"></div>');
        const $save = $('<button type="button" class="btn btn-sm btn-success id-update-riz" title="ذخیره ویرایش" aria-label="ذخیره ویرایش"><i class="fa fa-save" aria-hidden="true"></i></button>');
        const $delete = $('<button type="button" class="btn btn-sm btn-outline-danger id-delete-riz" title="حذف ریزمتره" aria-label="حذف ریزمتره"><i class="fa fa-trash" aria-hidden="true"></i></button>');
        $actions.append($save, $delete);
        cells.eq(9).empty().append($actions);
        $tr.find(".id-edit-sharh").trigger("focus");
    }

    function saveEditRizmetre($tr, afterSave) {
        if (!$tr || !$tr.length || !$tr.hasClass("editing") || savingRows.has($tr[0])) {
            if (typeof afterSave === "function") afterSave(false);
            return;
        }
        const data = buildUpdatePayload($tr);
        if (!String(data.payload.Sharh).trim()) {
            toastr.warning("شرح ریزمتره را وارد کنید.");
            $tr.find(".id-edit-sharh").trigger("focus");
            if (typeof afterSave === "function") afterSave(false);
            return;
        }
        savingRows.add($tr[0]);
        request(data.url, data.payload, function (response) {
            savingRows.delete($tr[0]);
            if (String(response).startsWith("OK")) {
                reloadData(data.itemCode, false, function () {
                    if (typeof afterSave === "function") afterSave(true);
                });
            } else {
                toastr.error(response === "READONLY" ? "این صورت‌وضعیت قفل شده است." : "ذخیره ریزمتره انجام نشد.");
                if (typeof afterSave === "function") afterSave(false);
            }
        });
    }

    root.on("click", ".id-update-riz", function (e) {
        e.preventDefault();
        e.stopPropagation();
        saveEditRizmetre($(this).closest(".riz-detail-row"));
    });

    root.on("click", ".riz-detail-row", function (e) {
        if ($(e.target).closest("button").length) return;
        const $target = $(this);
        const $active = root.find(".riz-detail-row.editing").not($target).first();
        if ($active.length) {
            const targetId = $target.data("riz-id");
            const $detail = $target.closest(".rizmetre-row");
            const $item = root.find('.item-row[data-item-key="' + $detail.data("rizmetre") + '"]');
            const itemCode = String($item.data("number"));
            saveEditRizmetre($active, function (saved) {
                if (saved && targetId) {
                    reloadData(itemCode, false, function () {
                        const $fresh = root.find('.riz-detail-row[data-riz-id="' + targetId + '"]');
                        if ($fresh.length) $fresh.trigger("click");
                    });
                }
            });
            return;
        }
        startEditRizmetre($target);
    });

    root.on("focusout", ".riz-detail-row.editing input", function (e) {
        if ($(e.relatedTarget).closest(".id-delete-riz, .id-update-riz").length) return;
        const $tr = $(this).closest(".riz-detail-row");
        setTimeout(function () {
            if ($tr.length && $tr.hasClass("editing") && !$tr[0].contains(document.activeElement) && !savingRows.has($tr[0])) {
                saveEditRizmetre($tr);
            }
        }, 0);
    });

    root.on("keydown", ".riz-detail-row.editing input", function (e) {
        if (e.key !== "Enter") return;
        e.preventDefault();
        const $tr = $(this).closest(".riz-detail-row");
        const $inputs = $tr.find("input:visible");
        const index = $inputs.index(this);
        if (index >= 0 && index < $inputs.length - 1) {
            $inputs.eq(index + 1).trigger("focus").select();
            return;
        }
        saveEditRizmetre($tr);
    });

    root.on("focusout", ".riz-input-row input", function (e) {
        const $row = $(this).closest(".riz-input-row");
        if ($(e.relatedTarget).closest(".riz-input-row").length) return;
        if ($(e.relatedTarget).closest(".id-save-riz").length) return;
        setTimeout(function () {
            if (!$row.length || $row.find(".id-riz-sharh").val()?.trim() === "") return;
            if ($row[0].contains(document.activeElement)) return;
            $row.find(".id-save-riz").trigger("click");
        }, 0);
    });

    root.on("keydown", ".riz-input-row input", function (e) {
        if (e.key !== "Enter") return;
        e.preventDefault();
        const $row = $(this).closest(".riz-input-row");
        const $inputs = $row.find("input:visible");
        const index = $inputs.index(this);
        if (index >= 0 && index < $inputs.length - 1) {
            $inputs.eq(index + 1).trigger("focus").select();
            return;
        }
        $row.find(".id-save-riz").trigger("click");
    });

    $(window).on("resize.increaseDecrease", function () {
        syncRizmetreColumnWidths();
    });

    reloadData();
})(jQuery);
