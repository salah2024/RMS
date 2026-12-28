(function ($) {
    "use strict";
    const root = $("#increaseDecreasePage");
    if (!root.length) return;

    const id = $("#HDFBarAvordUserID").val();
    const esc = value => $("<div/>").text(value == null ? "" : value).html();
    const fmt = value => Number(value || 0).toLocaleString("fa-IR", { minimumFractionDigits: 0, maximumFractionDigits: 2 });
    const money = value => Number(value || 0).toLocaleString("fa-IR", { maximumFractionDigits: 0 });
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

            (result.fehrests || []).forEach(function (fehrest) {
                html += '<tr class="fehrest-row"><td colspan="11">' + esc(fehrest.name) + '</td></tr>';
                html += '<tr class="chapter-summary-head">' +
                    '<th>شماره فصل</th><th>عنوان فصل</th><th>جمع برآورد شده</th>' +
                    '<th>اجرا شده</th><th>کارهای جدید</th><th>درصد جدید</th>' +
                    '<th>افزایش یافته</th><th>درصد افزایش</th><th>جمع کاهش یافته</th>' +
                    '<th>درصد کاهش</th><th></th></tr>';
                (fehrest.chapters || []).forEach(function (chapter) {
                    const key = "id-chapter-" + chapterIndex++;
                    html += '<tr class="chapter-row" data-target="' + key + '">' +
                        '<td class="num"><span class="toggle">−</span>' + esc(chapter.code) + '</td>' +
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

                    html += '<tr class="item-header-row" data-parent="' + key + '">' +
                        '<th>ردیف</th><th>شرح کامل</th><th>واحد</th><th>شماره آیتم</th>' +
                        '<th>مقدار اولیه منضم به پیمان</th><th>مقدار محاسبه شده تا پایان کار</th>' +
                        '<th>مقادیر افزایش یافته</th><th>مقادیر کاهش یافته</th>' +
                        '<th>قیمت واحد پایه منضم به پیمان</th><th>مبلغ افزایش یافته</th><th>مبلغ کاهش یافته</th></tr>';

                    let itemIndex = 0;
                    (chapter.items || []).forEach(function (item) {
                        itemIndex++;
                        html += '<tr class="item-row ' + (item.isStar ? "star-row " : "") + '" data-parent="' + key + '">' +
                            '<td class="num">' + fmt(itemIndex) + '</td><td>' + esc(item.description) + '</td><td class="num">' + esc(item.unit) + '</td>' +
                            '<td class="num">' + esc(faDigits(item.number)) + '</td>' +
                            td(item.a) + td(item.b) + td(item.c) + td(item.d) + '<td class="num">' + money(item.e) + '</td>' +
                            '<td class="num">' + money(item.f) + '</td><td class="num">' + money(item.g) + '</td></tr>';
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
                const opening = $(this).find(".toggle").text() === "+";
                root.find('[data-parent="' + key + '"]').toggle(opening);
                $(this).find(".toggle").text(opening ? "−" : "+");
            });
        })
        .fail(function (xhr) {
            $("#increaseDecreaseMessage").text(xhr.responseJSON && xhr.responseJSON.message
                ? xhr.responseJSON.message : "خطا در دریافت اطلاعات افزایش و کاهش.");
        });
})(jQuery);
