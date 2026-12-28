(function ($) {
    "use strict";
    const root = $("#increaseDecreasePage");
    if (!root.length) return;

    const id = $("#HDFBarAvordUserID").val();
    const esc = value => $("<div/>").text(value == null ? "" : value).html();
    const fmt = value => Number(value || 0) === 0 ? "" : Number(value).toLocaleString("fa-IR", { minimumFractionDigits: 0, maximumFractionDigits: 2 });
    const money = value => Number(value || 0) === 0 ? "" : Number(value).toLocaleString("fa-IR", { maximumFractionDigits: 0 });
    const faDigits = value => String(value == null ? "" : value).replace(/[0-9]/g, digit => "۰۱۲۳۴۵۶۷۸۹"[Number(digit)]);
    const td = value => '<td class="num">' + fmt(value) + '</td>';

    if (!id) {
        $("#increaseDecreaseMessage").text("ابتدا صورت‌وضعیت موردنظر را انتخاب کنید.");
        return;
    }

    $.get("/IncreaseDecrease/GetData", { barAvordUserId: id })
        .done(function (result) {
            if (!result || !result.success) {
                $("#increaseDecreaseMessage").text(result && result.message ? result.message : "اطلاعاتی یافت نشد.");
                return;
            }

            $("#increaseDecreaseTitle").text(result.sooratName || "افزایش کاهش");
            $("#increaseDecreaseContract").text("قرارداد: " + (result.contractName || ""));
            let html = "";
            let chapterIndex = 0;

            (result.fehrests || []).forEach(function (fehrest, fehrestIndex) {
                html += '<tr class="fehrest-summary-head">' +
                    '<th>ردیف</th><th>نام دفترچه فهرست بها</th><th>مبلغ برآوردی</th>' +
                    '<th>اجرا شده + تجهیز</th><th>قیمت جدید</th><th>درصد جدید</th>' +
                    '<th>افزایش یافته + قیمت جدید</th><th>درصد افزایش</th>' +
                    '<th>کاهش یافته</th><th>درصد کاهش</th><th></th></tr>';
                html += '<tr class="fehrest-row">' +
                    '<td class="num">' + faDigits(fehrestIndex + 1) + '</td>' +
                    '<td>' + esc(fehrest.name) + '</td>' +
                    '<td class="num">' + money(fehrest.p) + '</td>' +
                    '<td class="num">' + money(fehrest.q) + '</td>' +
                    '<td class="num">' + money(fehrest.r) + '</td>' +
                    '<td class="num">' + fmt(fehrest.s) + '%</td>' +
                    '<td class="num">' + money(fehrest.w) + '</td>' +
                    '<td class="num">' + fmt(fehrest.x) + '%</td>' +
                    '<td class="num">' + money(fehrest.y) + '</td>' +
                    '<td class="num">' + fmt(fehrest.z) + '%</td><td></td></tr>';
                html += '<tr class="chapter-summary-head">' +
                    '<th>شماره فصل</th><th>عنوان فصل</th><th>جمع برآورد شده</th>' +
                    '<th>اجرا شده</th><th>کارهای جدید</th><th>درصد جدید</th>' +
                    '<th>افزایش یافته</th><th>درصد افزایش</th><th>جمع کاهش یافته</th>' +
                    '<th>درصد کاهش</th><th></th></tr>';
                (fehrest.chapters || []).forEach(function (chapter) {
                    const key = "id-chapter-" + chapterIndex++;
                    html += '<tr class="chapter-row" data-target="' + key + '">' +
                        '<td class="num">' + esc(chapter.code) + '</td>' +
                        '<td>' + esc(chapter.name) + '</td>' +
                        '<td class="num">' + money(chapter.h) + '</td>' +
                        '<td class="num">' + money(chapter.i) + '</td>' +
                        '<td class="num">' + money(chapter.j) + '</td>' +
                        '<td class="num">' + fmt(chapter.k) + '%</td>' +
                        '<td class="num">' + money(chapter.l) + '</td>' +
                        '<td class="num">' + fmt(chapter.m) + '%</td>' +
                        '<td class="num">' + money(chapter.n) + '</td>' +
                        '<td class="num">' + fmt(chapter.o) + '%</td>' +
                        '<td class="muted"></td></tr>';

                    html += '<tr class="item-header-row" data-parent="' + key + '" style="display:none">' +
                        '<th>ردیف</th><th>شرح کامل</th><th>واحد</th><th>شماره آیتم</th>' +
                        '<th>مقدار اولیه منضم به پیمان</th><th>مقدار محاسبه شده تا پایان کار</th>' +
                        '<th>مقادیر افزایش یافته</th><th>مقادیر کاهش یافته</th>' +
                        '<th>قیمت واحد پایه منضم به پیمان</th><th>مبلغ افزایش یافته</th><th>مبلغ کاهش یافته</th></tr>';

                    let itemIndex = 0;
                    (chapter.items || []).forEach(function (item) {
                        itemIndex++;
                        const itemKey = key + "-item-" + itemIndex;
                        html += '<tr class="item-row ' + (item.isStar ? "star-row " : "") + '" data-parent="' + key + '" data-rizmetre-target="' + itemKey + '" style="display:none">' +
                            '<td class="num">' + fmt(itemIndex) + '</td><td>' + esc(item.description) + '</td><td class="num">' + esc(item.unit) + '</td>' +
                            '<td class="num">' + esc(faDigits(item.number)) + '</td>' +
                            td(item.a) + td(item.b) + td(item.c) + td(item.d) + '<td class="num">' + money(item.e) + '</td>' +
                            '<td class="num">' + money(item.f) + '</td><td class="num">' + money(item.g) + '</td></tr>';

                        const rizMetres = item.rizMetre || [];
                        html += '<tr class="rizmetre-row" data-rizmetre="' + itemKey + '" data-chapter="' + key + '" style="display:none"><td colspan="11">';
                        if (rizMetres.length) {
                            html += '<table class="rizmetre-detail-table"><thead><tr>' +
                                '<th>شماره</th><th>شرح ریزمتره</th><th>تعداد</th>' +
                                '<th>طول</th><th>عرض</th><th>ارتفاع</th><th>وزن</th><th>مقدار جزء</th><th>توضیحات</th>' +
                                '</tr></thead><tbody>';
                            rizMetres.forEach(function (rm) {
                                html += '<tr><td class="num">' + fmt(rm.shomareh) +
                                    '</td><td>' + esc(rm.sharh) + '</td><td class="num">' + fmt(rm.tedad) +
                                    '</td><td class="num">' + fmt(rm.tool) + '</td><td class="num">' + fmt(rm.arz) +
                                    '</td><td class="num">' + fmt(rm.ertefa) + '</td><td class="num">' + fmt(rm.vazn) +
                                    '</td><td class="num">' + fmt(rm.meghdarJoz) + '</td><td>' + esc(rm.des) + '</td></tr>';
                            });
                            html += '</tbody></table>';
                        } else {
                            html += '<div class="rizmetre-empty">برای این آیتم ریزمتره‌ای ثبت نشده است.</div>';
                        }
                        html += '</td></tr>';
                    });
                });
            });

            if (!html) {
                $("#increaseDecreaseMessage").text("برای این صورت‌وضعیت اطلاعاتی جهت نمایش وجود ندارد.");
                return;
            }

            $("#increaseDecreaseBody").html(html);
            $("#increaseDecreaseMessage").hide();
            $("#increaseDecreaseWrap").show();

            root.off("click.increaseDecrease", ".chapter-row").on("click.increaseDecrease", ".chapter-row", function () {
                const key = $(this).data("target");
                const opening = root.find('[data-parent="' + key + '"]:visible').length === 0;
                root.find('[data-parent="' + key + '"]').toggle(opening);
                if (!opening) {
                    root.find('[data-chapter="' + key + '"]').hide();
                    root.find('[data-parent="' + key + '"].item-row').removeClass("item-expanded");
                }
            });

            root.off("click.increaseDecrease", ".item-row").on("click.increaseDecrease", ".item-row", function () {
                const itemKey = $(this).attr("data-rizmetre-target");
                const detailRow = root.find('[data-rizmetre="' + itemKey + '"]');
                const opening = !detailRow.is(":visible");

                // در هر لحظه فقط ریزمتره‌های یک آیتم باز باشند.
                root.find(".rizmetre-row").not(detailRow).hide();
                root.find(".item-row").not(this).removeClass("item-expanded");

                detailRow.toggle(opening);
                $(this).toggleClass("item-expanded", opening);
            });
        })
        .fail(function (xhr) {
            $("#increaseDecreaseMessage").text(xhr.responseJSON && xhr.responseJSON.message
                ? xhr.responseJSON.message : "خطا در دریافت اطلاعات افزایش و کاهش.");
        });
})(jQuery);
