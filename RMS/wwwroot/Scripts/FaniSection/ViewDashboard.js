
$(document).ready(function () {
    ViewBarAvordClick();

});

$(document).on("mouseenter", ".action-menu", function() {
    var $menu = $(this);
    var $dropdown = $menu.data("activeDropdown");

    if (!$dropdown || !$dropdown.length) {
        $dropdown = $menu.find(".action-dropdown");
        $dropdown.appendTo("body");
        $menu.data("activeDropdown", $dropdown);
    }

    var rect = $menu.find(".action-btn")[0].getBoundingClientRect();

    $dropdown.css({
        display: "block",
        position: "fixed",
        top: "0px",
        left: "0px"
    });

    var menuHeight = $dropdown.outerHeight();
    var menuWidth = $dropdown.outerWidth();

    var top = rect.bottom + menuHeight <= window.innerHeight
        ? rect.bottom
        : rect.top - menuHeight;

    var left = Math.max(
        5,
        Math.min(
            rect.right - menuWidth,
            window.innerWidth - menuWidth - 5
        )
    );

    $dropdown.css({
        top: top,
        left: left
    });
});

// فقط وقتی ماوس از دکمه و منو خارج شود، منو بسته شود
$(document).on("mouseleave", ".action-menu", function() {
    var $menu = $(this);
    var $dropdown = $menu.data("activeDropdown");

    setTimeout(function() {
        if (
            !$menu.is(":hover") &&
            (!$dropdown || !$dropdown.is(":hover"))
        ) {
            if ($dropdown) {
                $dropdown.hide().appendTo($menu);
                $menu.removeData("activeDropdown");
            }
        }
    }, 150);
});

$(document).on("mouseleave", ".action-dropdown", function() {
    var $dropdown = $(this);

    setTimeout(function() {
        if (!$dropdown.is(":hover")) {
            var $menu = $(".action-menu").filter(function() {
                return $(this).data("activeDropdown")?.[0] === $dropdown[0];
            });

            if (!$menu.is(":hover")) {
                $dropdown.hide().appendTo($menu);
                $menu.removeData("activeDropdown");
            }
        }
    }, 150);
});

$(document).on("click", ".action-dropdown a", function() {
    var $dropdown = $(this).closest(".action-dropdown");

    // پیدا کردن منوی اصلی که این کادر متعلق به آن است
    var $menu = $(".action-menu").filter(function() {
        return $(this).data("activeDropdown")?.[0] === $dropdown[0];
    });

    $dropdown.hide().appendTo($menu);
    $menu.removeData("activeDropdown");
});


// بعد از این‌که جدولت پُر شد (مثلاً بعد از success هم می‌تونی بذاری یا در اسکریپت جدا)
// فیلتر کردن روی تغییر کاراکتر در input
$(document).on('keyup', '#txtSearchTitle', function () {
    var value = $(this).val().toLowerCase();

    $("#tableBody tr").each(function () {
        // ستون عنوان: سومین td (اولی مخفی، دومی شماره، سومی عنوان)
        var titleText = $(this).find("td:nth-child(3)").text().toLowerCase();

        if (titleText.indexOf(value) > -1) {
            $(this).show();
        } else {
            $(this).hide();
        }
    });
});

function Delete(btn1) {
    btn = $(btn1);
    //var btn = $(this);
    var id = btn.data("id");
    var row = btn.closest("tr");


    // جلوگیری از چند بار نمایش
    $(".confirm-box").remove();

    DeleteBaravord(id, row);

};

$(document).on("click", ".btnEditBaravordTitle", function (e) {
    e.preventDefault();
    e.stopPropagation();

    var $row = $(this).closest("tr");
    var $titleCell = $row.find("td:nth-child(3)");
    if ($titleCell.find(".baravord-title-editor").length) return;

    var currentTitle = $titleCell.text().trim();
    var id = $(this).data("id");

    var $input = $("<input>", {
        type: "text",
        class: "form-control form-control-sm baravord-title-editor",
        value: currentTitle,
        maxlength: 250
    }).css({ width: "70%", display: "inline-block" });

    var $save = $("<button>", {
        type: "button",
        class: "btn btn-sm btn-success ms-1",
        text: "ذخیره"
    });

    var $cancel = $("<button>", {
        type: "button",
        class: "btn btn-sm btn-secondary ms-1",
        text: "انصراف"
    });

    $titleCell.empty().append($input, $save, $cancel);
    $input.trigger("focus").select();

    $cancel.on("click", function (ev) {
        ev.stopPropagation();
        $titleCell.text(currentTitle);
    });

    $save.on("click", function (ev) {
        ev.stopPropagation();
        var newTitle = $input.val().trim();

        if (!newTitle) {
            toastr.warning("عنوان برآورد نمی‌تواند خالی باشد.");
            $input.trigger("focus");
            return;
        }

        $save.prop("disabled", true);
        $.ajax({
            type: "POST",
            url: "/BaravordUser/UpdateBaravordTitle",
            data: JSON.stringify({ id: id, title: newTitle }),
            contentType: "application/json; charset=utf-8",
            dataType: "json",
            success: function (response) {
                if (response && response.success) {
                    $titleCell.text(newTitle);
                    toastr.success("عنوان برآورد با موفقیت تغییر کرد.");
                } else {
                    $save.prop("disabled", false);
                    toastr.error(response && response.message
                        ? response.message
                        : "ویرایش عنوان انجام نشد.");
                }
            },
            error: function (xhr) {
                $save.prop("disabled", false);
                toastr.error(xhr.responseJSON && xhr.responseJSON.message
                    ? xhr.responseJSON.message
                    : "خطا در ذخیره عنوان برآورد.");
            }
        });
    });

    $input.on("keydown", function (ev) {
        if (ev.key === "Enter") $save.trigger("click");
        if (ev.key === "Escape") $cancel.trigger("click");
    });
});

$(document).on("click", ".btnConvert", function (e) {

    var btn = $(this);
    var id = btn.data("id");
    var row = btn.closest("tr");

    ConvertToGharardad(id, row);


});

function DeleteBaravord(id, row) {
    var vardata = new Object();
    vardata.Id = id;

    $.ajax({
        type: "POST",
        url: "/BaravordUser/DeleteBarAvordUser",
        data: JSON.stringify(vardata),
        contentType: "application/json; charset=utf-8",
        dataType: "json",
        success: function (response) {
            if (response == "OK") {
                toastr.success('حذف بدرستی صورت گرفت', 'موفق');

                // فقط اطلاعات جدول پروژه‌ها را مجدداً از سرور دریافت کن.
                ViewBarAvordClick();
            }
            else {
                toastr.error(response && response.message
                    ? response.message
                    : 'حذف پروژه انجام نشد', 'خطا');
            }
        },
        error: function (response) {
            toastr.error('مشکل در حذف برآورد', 'خطا');
        }
    });
}

function ConvertToGharardad(id, row) {
    var vardata = new Object();
    vardata.Id = id;
    $.ajax({
        type: "POST",
        url: "/BaravordUser/ConvertToGharardad",
        data: JSON.stringify(vardata),
        contentType: "application/json; charset=utf-8",
        dataType: "json",
        success: function (response) {
            if (response == "OK") {
                toastr.success('بدرستی تبدیل صورت گرفت', 'موفق');
                ViewBarAvordClick();
            }
            else {
                toastr.warning(
                    response && response.message
                        ? response.message
                        : 'تبدیل به قرارداد در این مرحله مجاز نیست.'
                );
            }
        },
        error: function (response) {
            toastr.error('مشکل در تبدیل', 'خطا');

        }
    });
}


////////////////

function Save() {
    NoeFB = $('#drdNoeFB').find(":selected").val();
    Year = $('#drdYear').val();
    UserName = $('#HDFUserName').val();
    Title = $('#txtTitle').val();
    var vardata = new Object();
    vardata.Title = Title;
    vardata.NoeFB = parseInt(NoeFB);
    vardata.Year = parseInt(Year);
    vardata.Type = 1;
    vardata.UserName = "salah"; //UserName;

    $.ajax({
        type: "POST",
        url: "/BaravordUser/CreateNewBU",
        data: JSON.stringify(vardata),
        contentType: "application/json; charset=utf-8",
        dataType: "json",
        success: function (response) {
            info = response.split('_');
            if (info[0] == "OK") {
                toastr.success('درج بدرستی صورت گرفت', 'موفق');
                $('#HDFID').val(info[1]);
                $('#HDFBAType').val(parseInt(info[2]));
                $('#HDFNoeFB').val(NoeFB);
                $('#HDFYear').val(Year);
                goToBarAvord(Title);
            }
            else if (info[0] == "NOK") {
                toastr.info('دسترسی نامعتبر', 'اطلاع');
            }
            else {
                toastr.error('مشکل در درج برآورد جدید', 'خطا');
            }
        },
        error: function (response) {
            toastr.error('مشکل در درج برآورد جدید', 'خطا');
        }
    });
}
////////

function OpenWorkflow(entityId) {
    window.location.href = "/WorkflowRuntime/Open?entityId=" + entityId;
}
////////////

function SaveInTable(btn) {
    $(btn).attr('disabled', true);
    // پیدا کردن ردیف والد
    var $row = $(btn).closest("tr");

    var selectedFB = [];
    $row.find("#new_noeFB input[type='checkbox']:checked").each(function () {
        selectedFB.push($(this).val());
    });

    var selectedFBString = selectedFB.join(',');


    // ساخت آبجکت ورودی ها از روی همان ردیف
    var inputs = {
        name: $row.find("input#new_name").val().trim(),
        noeFB: selectedFBString, //$row.find("select#new_noeFB").val(),
        //date: $row.find("input#new_date").val().trim(),
        year: $row.find("select#new_year").val(),
        type: 1// $row.find("select#new_Type").val()
    };

    // --- اعتبارسنجی ---
    if (inputs.name === "") {
        toastr.warning("عنوان وارد نشده است");
        return;
    }

    // if (!inputs.noeFB) {
    // 	toastr.warning("فهرست بها انتخاب نشده است");
    // 	return;
    // }

    if (selectedFB.length === 0) {
        toastr.warning("حداقل یک آیتم فهرست بها انتخاب شود");
        $(btn).removeAttr('disabled');
        return;
    }

    // if (inputs.date === "") {
    // 	toastr.warning("تاریخ وارد نشده است");
    // 	return;
    // }

    if (!inputs.year) {
        toastr.warning("سال انتخاب نشده است");
        return;
    }

    if (!inputs.type) {
        toastr.warning("نوع انتخاب نشده است");
        return;
    }

    // --- ساخت آبجکت نهایی برای ارسال به سرور ---
    var vardata = {
        Title: inputs.name,
        NoeFBs: inputs.noeFB,
        Year: parseInt(inputs.year),
        Type: parseInt(inputs.type),
        UserName: "salah"
    };

    // --- فراخوانی AJAX ---
    $.ajax({
        type: "POST",
        url: "/BaravordUser/CreateNewBU",
        data: JSON.stringify(vardata),
        contentType: "application/json; charset=utf-8",
        dataType: "json",

        success: function (response) {
            let info = response.split("_");

            if (info[0] === "OK") {

                toastr.success("درج با موفقیت انجام شد");

                // مقادیر برگشتی
                $("#HDFID").val(info[1]);
                $("#HDFBAType").val(info[2]);
                $("#HDFNoeFB").val(inputs.noeFB);
                $("#HDFYear").val(inputs.year);

                // پاک کردن مقادیر ردیف
                $row.find("input").val("");

                goToBarAvord(inputs.name);
            }
            else if (info[0] === "NOK") {
                toastr.info("دسترسی نامعتبر");
            }
            else {
                toastr.error("خطا در درج");
            }
        },

        error: function () {
            toastr.error("خطا در ارتباط با سرور");
            btn.removeAttr('disabled', true);
        }
    });
}
////////////

function SaveInTableSooratVaziat(btn, buId) {


    $(btn).attr('disabled', true);
    // پیدا کردن ردیف والد
    var $row = $(btn).closest("tr");

    var Title = $('#drdSooratVaziatTitle-' + buId + ' option:selected').text();
    FromDate = $('#SooratVaziatFromDate-' + buId).val();
    ToDate = $('#SooratVaziatToDate-' + buId).val();

    FromDateEn = convertPersianToEnglish(FromDate);
    ToDateEn = convertPersianToEnglish(ToDate);

    // --- اعتبارسنجی ---
    if (Title === "") {
        toastr.warning("عنوان وارد نشده است");
        return;
    }

    NoeFB = $("#HDFNoeFB").val();
    Year = $("#HDFYear").val();

    // --- ساخت آبجکت نهایی برای ارسال به سرور ---
    var vardata = {
        buId: buId,
        Title: Title,
        Year: Year,
        Type: 4,
        UserName: "salah",
        FromDate: FromDateEn,
        ToDate: ToDateEn
    };

    // --- فراخوانی AJAX ---
    $.ajax({
        type: "POST",
        url: "/BaravordUser/CreateNewSooratVaziat",
        data: JSON.stringify(vardata),
        contentType: "application/json; charset=utf-8",
        dataType: "json",

        success: function (response) {
            let info = response.split("_");

            if (info[0] === "OK") {

                toastr.success("درج با موفقیت انجام شد");

                // مقادیر برگشتی
                $("#HDFID").val(info[1]);
                $("#HDFBAType").val(info[2]);

                // پاک کردن مقادیر ردیف
                $row.find("input").val("");

                goToBarAvord(Title);
            }
            else if (info[0] === "NOK") {
                toastr.info("دسترسی نامعتبر");
            }
            else {
                toastr.error("خطا در درج");
            }
        },

        error: function () {
            toastr.error("خطا در ارتباط با سرور");
            btn.removeAttr('disabled', true);
        }
    });
}
////////////
function CreateBarAvordClick() {
    //FillNoeFB();
    $('#aCreateBarAvord').click();
}
/////
function ViewBarAvordClick() {
    // منوهایی که برای نمایش به body منتقل شده‌اند، قبل از بازسازی جدول
    // به محل اصلی برگردانده شوند تا بعد از حذف ردیف، روی صفحه باقی نمانند.
    $(".action-menu").each(function () {
        var $menu = $(this);
        var $dropdown = $menu.data("activeDropdown");

        if ($dropdown && $dropdown.length) {
            $dropdown.hide().appendTo($menu);
            $menu.removeData("activeDropdown");
        }
    });

    $("[id*=tableBody]").html('');
    $.ajax({
        type: "POST",
        url: "/BaravordUser/List",
        data: JSON.stringify(""),
        contentType: "application/json; charset=utf-8",
        dataType: "json",
        success: function (response) {
            const rowsById = {};
            response.forEach(item => { rowsById[String(item.buId).toLowerCase()] = item; });
            const orderedRows = [];
            response.filter(item => item.buType != 4).forEach(parent => {
                orderedRows.push(parent);
                response.filter(item => item.buType == 4 && item.parentId && String(item.parentId).toLowerCase() === String(parent.buId).toLowerCase()).forEach(statement => orderedRows.push(statement));
            });
            response.filter(item => item.buType == 4 && (!item.parentId || !rowsById[String(item.parentId).toLowerCase()])).forEach(statement => orderedRows.push(statement));
            $.each(orderedRows, function () {

                let actions = "";
                const item = this;
                const isContextOnly = item.isContextOnly === true;
                if (!isContextOnly) {
                // مشاهده و شماتیک
                if (item.canOpen && item.buType != 4) {
                    actions += `<a href="javascript:void(0)" onclick="OpenWorkflow('${item.buId}')">
                                <i class="fa fa-eye"></i> مشاهده
                    </a>`;
                }

                if (item.hasWorkflow) {
                    actions += `
                    <a href="javascript:void(0)"
                        onclick="SchimaStepsForCurrentBaravordUser('${item.buId}')">
                        <i class="fa fa-sitemap"></i> گردش کار
                    </a>`;
                }

                // ارسال اولیه
                if (!item.hasWorkflow && item.buType != 4) {

                    actions += `
                        <a href="javascript:void(0)"
                        onclick="StartWorkflow('${item.buId}')">
                        <i class="fa fa-check text-success"></i> ارسال
                    </a>`;
                }

                // تکمیل مرحله
                if (item.canApprove) {

                    actions += `
                        <a href="javascript:void(0)"
                        onclick="SubmitWorkflow('${item.buId}',${item.buType == 4 ? 2 : (item.buType == 2 ? 3 : 1)})">
                        <i class="fa fa-check text-success"></i> ${item.buType == 4 ? "ثبت نظر و ارسال" : "تایید و ارسال"}
                    </a>`;
                }

                // عدم تکمیل (برگشت)
                if (item.canReturn) {

                    actions += `
                        <a href="javascript:void(0)"
                        onclick="ReturnWorkflow('${item.buId}')">
                        <i class="fa fa-undo text-danger"></i> عودت
                        </a>`;
                }


                // ارسال به پیمانکار فقط پس از تکمیل گردش برآورد اولیه فعال می‌شود.
                if (item.buType == 2 && item.canSendToContractors) {

                    actions += `
                        <a href="javascript:void(0)"
                        onclick="CheckCurrentStepForNeedUsers('${item.buId}',3)">
                        <i class="fa fa-users text-primary"></i>
                        ارسال به پیمانکار جهت پیشنهاد قیمت
                        </a>`;
                }

                // تبدیل به قرارداد فقط پس از تکمیل گردش پیشنهاد قیمت فعال می‌شود.
                if (item.canConvertToContract) {

                    actions += `
                        <a href="javascript:void(0)"
                        class="btnConvert"
                        data-id="${item.buId}">
                        <i class="fa fa-recycle"></i> تبدیل به قرارداد
                    </a>`;
                }

                // ثبت و مشاهده صورت‌وضعیت فقط برای پیمانکارِ دارای دسترسی به قرارداد
                if (item.canCreateSooratVaziat) {
                    actions += `
                    <a href="javascript:void(0)"
                        onclick="OpenSooratVaziatFromMenu(this); return false;">
                        <i class="fa fa-file-text text-primary"></i> صورت وضعیت
                    </a>`;
                }

                // صورت وضعیت ارجاع‌شده: مشاهده دستیار و فهرست بها
                if (item.buType == 4 && item.canViewSooratVaziat) {
                    actions += `
                    <a href="javascript:void(0)"
                        class="btnOpenSooratVaziat"
                        data-id="${item.buId}">
                        <i class="fa fa-folder-open text-primary"></i> مشاهده صورت وضعیت
                    </a>`;
                }

                // ارجاع صورت وضعیت ثبت‌شده توسط پیمانکار به اولین ناظر گردش
                if (item.buType == 4 && item.canReferSooratVaziat) {
                    actions += `
                    <a href="javascript:void(0)"
                        class="btnReferSooratVaziat"
                        data-id="${item.buId}">
                        <i class="fa fa-share text-success"></i> ارجاع به ناظر
                    </a>`;
                }

                // ویرایش عنوان فقط برای مالک برآوردهای نوع ۱
                if (item.buType == 1 && item.isOwner) {
                    actions += `
                    <a href="javascript:void(0)"
                        class="btnEditBaravordTitle"
                        data-id="${item.buId}">
                        <i class="fa fa-pencil text-primary"></i> ویرایش عنوان
                    </a>`;
                }

                // حذف فقط برای مالک رکورد نمایش داده شود.
                if (item.isOwner && (item.buType != 4 || !item.hasWorkflow)) {
                    actions += `
                    <a href="javascript:void(0)"
                        onclick="Delete(this)"
                        data-id="${item.buId}">
                        <i class="fa fa-trash text-danger"></i> حذف
                    </a>`;
                }

                }
                let projectName = item.buName;

                // if (!item.isOwner) {
                //     projectName +=
                //         ` <span class="badge bg-warning text-dark">
                //            ارجاع شده   
                //          </span>`;
                // }


                var row =
                    $(`<tr data-noefb="${item.buNoeFB || ''}" data-can-create-soorat-vaziat="${item.canCreateSooratVaziat ? 'true' : 'false'}" onclick="MainTableClick(this,${item.buType})" ondblclick="MainTabledblClick(${item.buType},'${item.buName}')">
                <td style='display:none'></td>
                <td width="5%"></td>
                <td width="35%" style="text-wrap:auto;"></td>
                <td width="30%"></td>
                <td width="10%"></td>
                <td width="10%"></td>
                <td width="10%"></td>
                <td class="action-cell">
                    <div class="action-menu">
                        <button class="action-btn">
                            <i class="fa fa-cogs"></i>
                            </button>
                     <div class="action-dropdown">
                        ${actions}
                        </div>
                    </div>
                 </td>
                `)
                row.find("td:nth-child(1)").html(item.buId);
                row.find("td:nth-child(2)").html(toPersianDigits(item.buNum));
                row.find("td:nth-child(3)").html(item.buType == 4 && item.parentId ? "↳ " + projectName : projectName);
                row.find("td:nth-child(4)").html(item.noeFBName);
                row.find("td:nth-child(5)").html(toPersianDigits(item.buInsertDateSolar));
                row.find("td:nth-child(6)").html(
                    item.buType == 1 ? "برآورد" :
                    item.buType == 2 ? "پیشنهاد قیمت" :
                    item.buType == 3 ? "قرارداد" :
                    item.buType == 4 ? "صورت وضعیت" : "نامشخص"
                );
                row.find("td:nth-child(7)").html(toPersianDigits(item.buYear));

                row.find("td:nth-child(8)").html(item.buNoeFB);
                if (item.buType == 4 && item.parentId) {
                    row.css({
                        "background-color": "#f7f9fc",
                        "border-right": "4px solid #8aa6c1",
                        "font-size": "0.95em"
                    });
                }

                if (isContextOnly) {
                    row.css({"background-color":"#f1f3f5","font-weight":"600"});
                    // ردیف قراردادِ والد حتی اگر فقط برای نمایش زمینه آمده باشد،
                    // باید امکان باز و بسته کردن صورت‌وضعیت‌های زیرمجموعه را داشته باشد.
                    if (item.buType != 3) {
                        row.removeAttr("onclick ondblclick").find(".action-menu").remove();
                    } else {
                        row.find(".action-menu").remove();
                    }
                }

                if (item.buType == 4 && item.parentId) {
                    // صورت‌وضعیت در جدول تو‌در‌توی قرارداد خودش قرار می‌گیرد؛
                    // بنابراین دیگر یک ردیف مستقل در جدول اصلی نیست.
                    $("#sooratRows_" + String(item.parentId).replace(/-/g, "")).append(row);
                } else {
                    $("#tableBody").append(row);

                    if (item.buType == 3) {
                        var rowFree = $(`<tr class="contract-details-row" data-contract-id="${item.buId}" style="display:none;">
                            <td colspan="8" style="padding:0 !important;background:#f4f7fb;">
                                <div class="contract-soorat-container">
                                    <table class="table table-sm contract-soorat-table" style="margin:0;background:#fff;">
                                        <thead>
                                            <tr style="background:#e8eef6;color:#34465d;">
                                                <th style="display:none"></th>
                                                <th style="width:5%">شماره</th>
                                                <th style="width:35%">عنوان صورت‌وضعیت</th>
                                                <th style="width:30%">فهرست بها</th>
                                                <th style="width:10%">تاریخ</th>
                                                <th style="width:10%">نوع</th>
                                                <th style="width:10%">سال</th>
                                                <th style="width:60px">عملیات</th>
                                            </tr>
                                        </thead>
                                        <tbody id="sooratRows_${String(item.buId).replace(/-/g, "")}"></tbody>
                                    </table>
                                    <div style="display:none;margin:5px;" id="divSooratVaziat_${item.buId}"></div>
                                </div>
                            </td>
                        </tr>`);
                        $("#tableBody").append(rowFree);
                    }
                }

            });
        },
        error: function (response) {
            toastr.error('مشکل در بارگذاری برآورد', 'خطا');
        }
    });
}
//////////


function CheckCurrentStepForNeedUsers(id,proccesType)
{
    $.ajax({
        url: "/WorkflowRuntime/CheckCurrentStepForNeedUsers",
        type: "POST",
        data: {
            entityId: id,
            proccesType: proccesType
        },
        success: function(res) {
            if (!res.success) {
                toastr.error(res.message);
                return;
            }

            

            if (!res.needSelectReceiver) {

                if (proccesType == 1) {
                    DoSubmit(id, null, proccesType, comment);
                }
                else if (proccesType == 3) {
                    // پیشنهاد قیمت بدون نمایش انتخاب پیمانکار نباید ارسال شود.
                    toastr.error("مرحله اول گردش پیشنهاد قیمت برای انتخاب پیمانکار آماده نشده است.");
                }
                return;
            }

            ShowReceiverDialog(id, res.users, proccesType, comment);
        },
        error: function(xhr) {
            toastr.error(xhr.responseJSON?.message || "خطا در بررسی گیرندگان");
        }
    });
}

function SendToContractors(id, receiversUserId) {

    $.ajax({
        url: "/BaravordUser/PishnahadGhyamatWorkFlow",
        type: "POST",
        traditional: true,
        data: {
            entityId: id,
            selectedUsers: receiversUserId
        },
        success: function (res) {
            if (res.success) {
                toastr.success("گردش پیشنهاد قیمت با موفقیت آغاز شد.");
                ViewBarAvordClick();
            } else {
                toastr.info(res.message || "امکان ارسال به پیمانکار وجود ندارد.");
            }

        },
        error: function (xhr) {
            toastr.error(xhr.responseJSON?.message || "خطا در ارسال به پیمانکار");
        }
    });

}

/////////////////
function ApproveWorkflow(id) {

    if (!confirm("آیا مرحله تکمیل شده است؟"))
        return;

    $.ajax({

        url: "/WorkflowRuntime/Approve",

        type: "POST",

        data: {

            entityId: id,

            comment: ""

        },

        success: function (res) {

            toastr.success(res.message);

            ViewBarAvordClick();

        },

        error: function () {

            toastr.error("خطا در انجام عملیات");

        }

    });

}

////////////

function StartWorkflow(id)
{
    $.ajax({

        url: "/WorkflowRuntime/StartWorkFlow",

        type: "POST",

        data: {

            entityId: id,

        },

        success: function(res) {
            toastr.success("بدرستی در گردش کار ثبت گردید");

            ViewBarAvordClick();
        }
    });
}
///////////////////

function SubmitWorkflow(id, proccesType) {

    let comment = "";
    if (proccesType == 2) {
        comment = prompt("نظر یا توضیحات ناظر را وارد کنید (اختیاری):", "");
        if (comment === null)
            return;
    }

    $.ajax({

        url: "/WorkflowRuntime/CheckNextStepForNeedUsers",

        type: "POST",

        data: {

            entityId: id,
            proccesType: proccesType

        },

        success: function (res) {

            debugger;

            if (!res.success)
                return;

            if (!res.needSelectReceiver) {

                //if (proccesType == 1) {
                DoSubmit(id, null, proccesType, comment);
                // }
                // else if (proccesType == 2) {

                //     SendToContractors(entityId, null);
                // }
                return;

            }

            ShowReceiverDialog(id, res.users, proccesType, comment);
        }
    });

}



function ShowReceiverDialog(entityId, users, proccesType, comment) {

    let html = "";

    html += "<div id='receiverList' style='max-height:300px; overflow-y:auto;'>";

    $.each(users, function (index, user) {

        html += `
            <div class="form-check mb-2" style="padding:8px; border-bottom:1px solid #eee;">
                <label style="display:flex; align-items:center; gap:8px; cursor:pointer; margin:0;">
                    <input type="checkbox"
                           class="receiver-checkbox"
                           value="${user.id}">
                    <span>${user.fullName}</span>
                </label>
            </div>
        `;

    });

    html += "</div>";

    bootbox.dialog({
        title: "انتخاب گیرندگان",
        message: html,
        buttons: {
            ok: {
                label: "ارسال",
                className: "btn-success",

                callback: function () {

                    let selectedUsers = [];

                    $(".receiver-checkbox:checked").each(function () {
                        selectedUsers.push($(this).val());
                    });

                    if (selectedUsers.length === 0) {
                        bootbox.alert("لطفاً حداقل یک گیرنده انتخاب کنید.");
                        return false;
                    }

                    if (proccesType == 1 || proccesType == 2) {
                        DoSubmit(
                            entityId,
                            selectedUsers,
                            proccesType,
                            comment
                        );
                     }
                    else if (proccesType == 3) {
                        SendToContractors(
                            entityId,
                            selectedUsers
                        );
                    }
                }
            },

            cancel: {
                label: "انصراف"
            }
        }
    });
}

function DoSubmit(entityId, receiversUserId, proccesType, comment) {
    debugger;

    $.ajax({

        url: "/WorkflowRuntime/Submit",

        type: "POST",
        traditional: true,
        data: {

            entityId: entityId,

            receiversUserId: receiversUserId,

            comment: comment || "",

            proccesType: proccesType

        },

        success: function (res) {
            debugger;

            if (res.success) {

                toastr.success(res.message);

                ViewBarAvordClick();
            }
            else {

                toastr.info(res.message);
            }

        },
        error: function (xhr) {
            debugger;

            toastr.error(xhr.responseJSON?.message || "خطا در ارسال اطلاعات");
        }

    });
}

//////////////////////
///////شماتیک گردش کار
/////////////////////


function ActionInfo(action) {

    switch (action) {

        case 1:
            return {
                title: "انجام مرحله",
                icon: "✓",
                css: "submit"
            };


        case 2:
            return {
                title: "تایید",
                icon: "✔",
                css: "approve"
            };


        case 3:
            return {
                title: "اصلاح",
                icon: "✎",
                css: "revision"
            };


        case 4:
            return {
                title: "رد",
                icon: "✖",
                css: "reject"
            };


        case 5:
            return {
                title: "لغو",
                icon: "⛔",
                css: "cancel"
            };

        default:
            return {
                title: "در انتظار تایید",
                icon: "✓",
                css: "waiting"
            };

    }

}

function StatusTitle(status) {

    let data = {

        1: "ایجاد شده",
        2: "در حال انجام",
        3: "متوقف شده",
        4: "تکمیل شده",
        5: "رد شده",
        6: "لغو شده"

    };


    return data[status];

}

function PersianDate(value) {

    return new persianDate(value)
        .format("YYYY/MM/DD HH:mm");

}




function SchimaStepsForCurrentBaravordUser(id) {

    $.ajax({

        url: "/WorkflowStep/GetSchimaStepsForCurrentBaravordUser",

        type: "POST",

        data: {
            entityId: id
        },

        success: function (res) {

            RenderWorkflow(res);

        },

        error: function (xhr) {

            toastr.error("خطا در دریافت اطلاعات گردش کار");

        }

    });

}

////////////////////////////////
/////////////انتهای شماتیک گردش کار
/////////////////////////////
function ReturnWorkflow(id) {

    let comment =
        prompt("علت بازگشت را وارد نمایید");

    if (comment == null)
        return;

    $.ajax({

        url: "/WorkflowRuntime/Revision",

        type: "POST",

        data: {

            entityId: id,

            comment: comment

        },

        success: function (res) {

            toastr.success(res.message);

            ViewBarAvordClick();

        },

        error: function () {

            toastr.error("خطا در انجام عملیات");

        }

    });

}

/////////
function MainTabledblClick(Type, Title) {
    $('#HDFBAType').val(Type);
    if (Type == 1) {
        goToBarAvord(Title);
    }
    else if (Type == 4) {
        goToBarAvordSV($('#HDFID').val(), 4, 'صورت وضعیت');
    }
}
/////////

////////////
function OpenSooratVaziatFromMenu(anchor) {
    var $dropdown = $(anchor).closest(".action-dropdown");
    var $menu = $(".action-menu").filter(function () {
        return $(this).data("activeDropdown")?.[0] === $dropdown[0];
    });
    var $row = $menu.closest("tr");

    if ($row.length) {
        MainTableClick($row[0], 3);
    }
}

$(document).on("click", ".btnOpenSooratVaziat", function (e) {
    e.preventDefault();
    e.stopPropagation();

    var $row = $(this).closest("tr");
    var id = $(this).data("id");
    var title = $row.find("td:nth-child(3)").text().trim();

    $('#HDFID, #HDFBarAvordUserID').val(id);
    $('#HDFBAType').val(4);
    $('#HDFYear').val(convertPersianToEnglish($row.find("td:nth-child(7)").text().trim()));
    $('#HDFNoeFB').val($row.attr("data-noefb") || "");

    goToBarAvord(title);
});

$(document).on("click", ".btnReferSooratVaziat", function (e) {
    e.preventDefault();
    e.stopPropagation();

    var $button = $(this);
    var id = $button.data("id");

    if (!confirm("صورت وضعیت برای ناظر ارسال شود؟"))
        return;

    $button.addClass("disabled").css("pointer-events", "none");

    $.ajax({
        type: "POST",
        url: "/BaravordUser/ReferSooratVaziatToNazer",
        data: { entityId: id },
        success: function (response) {
            if (response && response.success) {
                toastr.success(response.message || "صورت وضعیت به ناظر ارجاع شد.");
                ViewBarAvordClick();
            } else {
                toastr.error(response && response.message
                    ? response.message
                    : "ارجاع صورت وضعیت انجام نشد.");
                $button.removeClass("disabled").css("pointer-events", "");
            }
        },
        error: function (xhr) {
            toastr.error(xhr.responseJSON && xhr.responseJSON.message
                ? xhr.responseJSON.message
                : "خطا در ارجاع صورت وضعیت به ناظر.");
            $button.removeClass("disabled").css("pointer-events", "");
        }
    });
});

function MainTableClick(Obj, Type) {
    var $row = $(Obj);

    // انتخاب ردیف جاری
    $('.rowSelected').removeClass('rowSelected');
    $row.addClass('rowSelected');

    // اطلاعات پروژه از ردیف انتخاب‌شده
    var projectId = $row.find("td:nth-child(1)").text().trim();
    var projectTitle = $row.find("td:nth-child(3)").text().trim();
    var projectYear = $row.find("td:nth-child(7)").text().trim();
    var noeFB = $row.attr('data-noefb') || '';

    // شناسه پروژه جاری در Layout سراسری نگهداری می‌شود.
    // HDFID برای بخش‌های قدیمی حفظ می‌شود.
    $('#HDFID, #HDFBarAvordUserID').val(projectId);
    $('#HDFYear').val(convertPersianToEnglish(projectYear));
    $('#HDFBAType').val(Type);
    $('#HDFNoeFB').val(noeFB);

    // عنوان پروژه انتخاب‌شده در سربرگ بالای صفحه
    var currentProjectTitle = projectYear + " - " + projectTitle;
    $('#aCurrentProject, #spanProjectTitle').text(currentProjectTitle);

    if (Type == 3) {
        // جزئیات هر قرارداد فقط زیر همان ردیف باز و بسته می‌شود.
        var $details = $('#tableBody .contract-details-row').filter(function () {
            return String($(this).attr('data-contract-id')).toLowerCase() === String(projectId).toLowerCase();
        });
        $details.toggle();

        if ($row.attr("data-can-create-soorat-vaziat") === "true") {
            GetSooratVaziat(projectId);
        }
    }
}


/////
function ViewBarAvordReportClick() {
    $.ajax({
        type: "POST",
        url: "/BaravordUser/List",
        data: JSON.stringify(""),
        contentType: "application/json; charset=utf-8",
        dataType: "json",
        success: function (response) {
            $("[id*=table]").html('');
            var row = $("[id*=table] tr:last-child").clone(true);
            var row = $("<thead><tr><td style='display:none'></td><td >شماره</td ><td >عنوان</td><td >فهرست بها</td><td >تاریخ</td><td >نوع</td><td >سال</td><td style='display:none'></td></tr></thead>")
            $("[id*=table]").append(row);
            $("[id*=table] tr").not($("[id*=table] tr:first-child")).remove();
            $.each(response, function () {
                var row = $(`<tr><td style="display:none"></td><td width="10%"></td ><td width="30%"></td>
                                      <td width="20%"></td><td width="30%"></td><td width="10%"></td><td width="10%"></td>
                                      <td style="display:none"></td></tr>
                                      `)
                row.find("td:nth-child(1)").html(item.ID);
                row.find("td:nth-child(2)").html(item.Num);
                row.find("td:nth-child(3)").html(item.Name);
                row.find("td:nth-child(4)").html(item.NoeFBName);
                row.find("td:nth-child(5)").html(item.Date);
                row.find("td:nth-child(6)").html(item.Type);
                row.find("td:nth-child(7)").html(item.Year);
                row.find("td:nth-child(8)").html(item.NoeFB);
                $("[id*=table]").append(row);
            });
            $("[id*=table] tr").click(function () {
                $('.rowSelected').removeClass('rowSelected');
                $(this).addClass('rowSelected');
                $('#HDFID').val($(this).find("td:nth-child(1)").html());
                $('#HDFBAType').val($(this).find("td:nth-child(6)").html());
                $('#HDFYear').val(convertPersianToEnglish($(this).find("td:nth-child(7)").html()));
                $('#HDFNoeFB').val($(this).find("td:nth-child(8)").html());
            });

            $("[id*=table] tr").dblclick(function () {
                goToBarAvordReport();
            });

            $('#aViewBarAvordReport').click();
        },
        error: function (response) {
            toastr.error('مشکل در بارگذاری برآورد', 'خطا');
        }
    });
}

///////
function GetJamBarAvordAll(buId) {
    BarAvordId = buId;
    Year = parseInt($('#HDFYear').val());

    var vardata = new Object();
    vardata.Year = Year;
    vardata.BarAvordId = BarAvordId;
    $.ajax({
        type: "post",
        url: "/BarAvordUser/CalculateBarAvordAll",
        data: JSON.stringify(vardata),
        contentType: "application/json; charset=utf-8",
        dataType: "json",
        success: function (response) {
            jameFasl = response.jameFasl;
            jameFaslStar = response.jameFaslStar;
            jameFaslKol = response.jameFaslKol;
            jameFaslInZarib = response.jameFaslInZarib;
            jameFaslStarInZarib = response.jameFaslStarInZarib;
            jameFaslKolInZarib = response.jameFaslKolInZarib;
            $('#tdJamBarAvordKolWithZarib-' + buId).html(formatNumber(jameFaslKolInZarib.toFixed(0)));
            //$('#tdJamBarAvordKolWithZaribPGh-' + buId).html(formatNumber(jameFaslKolInZarib.toFixed(0)));
        },
        error: function (response) {
            toastr.error('خطا', 'خطا');
        }
    });
}


function GetPishnahadGhaymat(buId) {

    CompanyId = $('#HDFCompanyID').val();

    BarAvordUserId = buId;// $('#HDFBarAvordUserID').val();
    //NoeFB = parseInt($('#HDFNoeFB').val());
    Year = parseInt($('#HDFYear').val());

    var vardata = new Object();
    //vardata.NoeFBId = NoeFB;
    vardata.Year = Year;
    vardata.BarAvordUserId = BarAvordUserId;
    vardata.CompanyId = CompanyId;

    $.ajax({
        type: "post",
        url: "/PishnahadGhaymat/GetSumAllWithTajhiz",
        data: JSON.stringify(vardata),
        contentType: "application/json; charset=utf-8",
        dataType: "json",
        success: function (response) {

            SumPishnahadPaymanKarTajhiz = response.sumPishnahadPaymanKarTajhiz;

            $('#tdJamBarAvordKolWithZaribPGh-' + buId).html(formatNumber(SumPishnahadPaymanKarTajhiz.toFixed(0)));

        },
        error: function (response) {
            toastr.error('خطا', 'خطا');
        }
    });
}


////
function EditSooratVaziat(btn, id) {
    var $row = $(btn).closest("tr");
    if ($row.data("editing")) return;

    var old = {
        title: $row.find("td:eq(1)").text().trim(),
        fromDate: $row.find("td:eq(2)").text().trim(),
        toDate: $row.find("td:eq(3)").text().trim(),
        actions: $row.find("td:eq(7)").html()
    };

    $row.data("editing", true);

    var $title = $("<input>", { type: "text", class: "form-control form-control-sm", maxlength: 250 }).val(old.title);
    var $from = $("<input>", { type: "text", class: "form-control form-control-sm", placeholder: "از تاریخ" }).val(old.fromDate);
    var $to = $("<input>", { type: "text", class: "form-control form-control-sm", placeholder: "تا تاریخ" }).val(old.toDate);

    $row.find("td:eq(1)").empty().append($title);
    $row.find("td:eq(2)").empty().append($from);
    $row.find("td:eq(3)").empty().append($to);

    var $actions = $row.find("td:eq(7)").empty();
    var $save = $("<button>", { type: "button", class: "ButtonRowsSaveStyle", title: "ذخیره" })
        .html('<i class="fa fa-save SaveRMUStyle"></i>');
    var $cancel = $("<button>", { type: "button", class: "ButtonRowsSaveStyle", title: "انصراف" })
        .html('<i class="fa fa-times text-danger"></i>');
    $actions.append($save, $cancel);

    if ($.fn.persianDatepicker) {
        $from.persianDatepicker({
            format: "YYYY/MM/DD", autoClose: true, initialValue: false,
            observer: true, theme: "light", maxDate: new persianDate().valueOf()
        });
        $to.persianDatepicker({
            format: "YYYY/MM/DD", autoClose: true, initialValue: false,
            observer: true, theme: "light", maxDate: new persianDate().valueOf()
        });
    }

    $cancel.on("click", function () {
        $row.find("td:eq(1)").text(old.title);
        $row.find("td:eq(2)").text(old.fromDate);
        $row.find("td:eq(3)").text(old.toDate);
        $row.find("td:eq(7)").html(old.actions);
        $row.removeData("editing");
    });

    $save.on("click", function () {
        var title = $title.val().trim();
        var fromDate = convertPersianToEnglish($from.val().trim());
        var toDate = convertPersianToEnglish($to.val().trim());

        if (!title) {
            toastr.warning("عنوان صورت وضعیت نمی‌تواند خالی باشد.");
            $title.trigger("focus");
            return;
        }
        if (fromDate && toDate && fromDate > toDate) {
            toastr.warning("تاریخ شروع نمی‌تواند بعد از تاریخ پایان باشد.");
            return;
        }

        $save.prop("disabled", true);
        $.ajax({
            type: "POST",
            url: "/BaravordUser/UpdateSooratVaziat",
            data: JSON.stringify({ id: id, title: title, fromDate: fromDate, toDate: toDate }),
            contentType: "application/json; charset=utf-8",
            dataType: "json",
            success: function (response) {
                if (response && response.success) {
                    $row.find("td:eq(1)").text(title);
                    $row.find("td:eq(2)").text(fromDate ? toPersianDigits(fromDate) : "");
                    $row.find("td:eq(3)").text(toDate ? toPersianDigits(toDate) : "");
                    $row.find("td:eq(7)").html(old.actions);
                    $row.removeData("editing");
                    toastr.success(response.message || "صورت وضعیت ویرایش شد.");
                } else {
                    $save.prop("disabled", false);
                    toastr.error(response && response.message ? response.message : "ویرایش صورت وضعیت انجام نشد.");
                }
            },
            error: function (xhr) {
                $save.prop("disabled", false);
                toastr.error(xhr.responseJSON && xhr.responseJSON.message
                    ? xhr.responseJSON.message
                    : "خطا در ذخیره اطلاعات صورت وضعیت.");
            }
        });
    });
}

function GetSooratVaziat(buId) {

    CompanyId = $('#HDFCompanyID').val();
    Year = parseInt($('#HDFYear').val());


    var vardata = new Object();
    vardata.BaravordUserId = buId;
    vardata.CompanyId = CompanyId;
    vardata.Year = Year;

    $.ajax({
        type: "POST",
        url: "/BaravordUser/ListSooratVaziat",
        data: JSON.stringify(vardata),
        contentType: "application/json; charset=utf-8",
        dataType: "json",
        success: function (response) {


            barAvord = response.barAvord;
            PGhDate = response.pGhDate;// '1402/02/02';
            //PGhMablagh = response.pGhMablagh;// 45345345;

            var str = `
            <table>
                <tr style="background-color:#ccc;">
                    <td style="width:5%">شماره
                    </td>
                    <td style="width:25%">عنوان
                    </td>
                    <td style="width:10%">از تاریخ
                    </td>
                    <td style="width:10%">تا تاریخ
                    </td>
                    <td style="width:13%">مبلغ (ریال)
                    </td>
                    <td style="width:13%">تعدیل
                    </td>
                    <td style="width:13%">مابه التفاوت
                    </td>
                    <td style="width:11%">عملیات
                    </td>
                </tr>
                `;

            lastNum = 0;
            lastDate = '';

            str += `
                <tr ondblclick="goToBarAvordSV('${buId}',2,'برآورد اولیه')">
                    <td>
                    </td>
                    <td>برآورد اولیه
                    </td>
                    <td>
                    </td>
                    <td>
                    </td>
                    <td>
                        <span id="tdJamBarAvordKolWithZarib-${buId}">
                        </span>
                    </td>
                    <td>
                    </td>
                    <td>
                    </td>
                    <td>
                    </td>
                 </tr>
            `
            str += `
                 <tr style="background-color: rgb(165 182 205);" ondblclick="goToPishnahadGhaymat('${buId}',2,'پیشنهاد قیمت')">
                    <td>
                    </td>
                    <td>پیشنهاد قیمت
                    </td>
                    <td>
                        <span id="tdDatePGh-${buId}">
                            ${toPersianDigits(PGhDate)}
                        </span>
                    </td>
                    <td>
                    </td>
                    <td>
                        <span id="tdJamBarAvordKolWithZaribPGh-${buId}">
                        </span>
                    </td>
                    <td>
                    </td>
                    <td>
                    </td>
                    <td>
                    </td>
                 </tr>
            `


            if (barAvord.length != 0) {

                $.each(barAvord, function () {
                    jameFaslKolInZarib = formatNumber(item.calculateBarAvord.jameFaslKolInZarib.toFixed(0));

                    if (parseInt(lastNum) < parseInt(item.buNum)) {
                        lastNum = parseInt(item.buNum);
                        lastDate = item.toDate;
                    }

                    str += `
                    <tr ondblclick="goToBarAvordSV('${item.buId}',${item.buType},'${item.buName}')">
                    <td>${item.buNum}
                    </td>
                    <td> ${item.buName}
                    </td>
                    <td>${toPersianDigits(item.fromDate)}
                    </td>
                    <td>${toPersianDigits(item.toDate)}
                    </td>
                    <td>
                        <span id="tdJamBarAvordKolWithZarib-${item.buId}">
                            ${jameFaslKolInZarib}
                        </span>
                    </td>
                    <td>
                        <span class="spanAllTadilStyle" id="AllTadil-${item.buId}" onclick="OnClickShowTadilIndex('${item.buId}',${item.buType},'${item.buName}')"></span>
                    </td>
                    <td>
                    </td>
                    <td>
                        ${item.canEdit ? `<button type="button" onclick="EditSooratVaziat(this,'${item.buId}')" class="ButtonRowsSaveStyle" title="ویرایش صورت وضعیت" style="float:unset;">
                            <i class="fa fa-pencil text-primary"></i>
                        </button>` : ''}
                        <button type="button" onclick="Delete(this)" class="ButtonRowsSaveStyle btnDelete" style="float:unset;" data-id="${item.buId}">
                            <i id="iSave" class="fa fa-trash DelRMUStyle"></i>
                        </button>
                    </td>
                    </tr>
                `;
                });
            }


            lastNum++;

            str += `
                <tr style="background-color: #cfc3a9;">
                    <td style="width:5%">
                    <i class="fa fa-plus SaveRMUStyle"></i>
                    </td>
                    <td style="width:25%;">
                    <select id="drdSooratVaziatTitle-${buId}" style="height: 26px;" class="form-control input">
                        <option value="1">صورت وضعیت موقت شماره ${lastNum}</option>
                        <option value="2">صورت وضعیت ماقبل قطعی</option>
                        <option value="3">صورت وضعیت قطعی</option>
                    </select>
                    </td>
                    <td style="width:10%">
                        <input id="SooratVaziatFromDate-${buId}" type="text" class="form-control datepicker-input" placeholder="از تاریخ" />
                    </td>
                    <td style="width:10%">
                        <input id="SooratVaziatToDate-${buId}" type="text" class="form-control datepicker-input" placeholder="تا تاریخ"/>
                    </td>
                    <td style="width:13%">
                    </td>
                    <td style="width:13%">
                    </td>
                    <td style="width:13%">
                    </td>
                    <td style="width:11%"><button  type="button" onclick="SaveInTableSooratVaziat(this,'${buId}')" class="ButtonRowsSaveStyle"><i id="iSave" class="fa fa-save SaveRMUStyle"></i></button>
                    </td>
                </tr>
                </table>
                `;

            $('#divSooratVaziat_' + buId).html(str);

            // ================================
            // تا تاریخ
            // ================================

            $(`#SooratVaziatToDate-${buId}`).prop('disabled', true);

            $(`#SooratVaziatToDate-${buId}`).persianDatepicker({
                format: 'YYYY/MM/DD',
                autoClose: true,
                initialValue: false,
                observer: true,
                theme: 'light',
                maxDate: new persianDate().valueOf()
            });


            // ================================
            // از تاریخ
            // ================================

            var minDateValue = null;

            if (lastDate) {

                var enDate = faToEn(lastDate);
                var p = enDate.split('/');

                var oneDay = 24 * 60 * 60 * 1000;

                minDateValue = new persianDate([
                    +p[0],
                    +p[1],
                    +p[2]
                ]).valueOf() + oneDay;
            }

            $(`#SooratVaziatFromDate-${buId}`).persianDatepicker({

                format: 'YYYY/MM/DD',
                autoClose: true,
                initialValue: false,
                observer: true,
                theme: 'light',
                maxDate: new persianDate().valueOf(),
                minDate: minDateValue,

                onSelect: function (unix) {

                    $(`#SooratVaziatToDate-${buId}`).prop('disabled', false);

                    $(`#SooratVaziatToDate-${buId}`).val('');

                    $(`#SooratVaziatToDate-${buId}`).data('datepicker').destroy();

                    var oneDay = 24 * 60 * 60 * 1000;

                    $(`#SooratVaziatToDate-${buId}`).persianDatepicker({
                        format: 'YYYY/MM/DD',
                        autoClose: true,
                        initialValue: false,
                        observer: true,
                        theme: 'light',
                        minDate: unix + oneDay,
                        maxDate: new persianDate().valueOf()
                    });
                }
            });




            $('#divSooratVaziat_' + buId).toggle();


            GetJamBarAvordAll(buId);
            GetPishnahadGhaymat(buId);

            $.each(barAvord, function () {
                debugger;
                GetTadilValue(item.buId);
            });
        },
        error: function (response) {
            toastr.error('مشکل در بارگذاری برآورد', 'خطا');
        }
    });
}


function GetTadilValue(SVId) {
    debugger;
    CompanyId = $('#HDFCompanyID').val();
    Year = parseInt($('#HDFYear').val());

    strUrl = '/TadilIndex/SumTadilIndex';

    var vardata = new Object();
    vardata.SVId = SVId;
    vardata.CompanyId = CompanyId;
    vardata.Year = Year;

    $.ajax({
        type: "post",
        url: strUrl,
        data: JSON.stringify(vardata),
        contentType: "application/json; charset=utf-8",
        dataType: "json",
        success: function (response) {
            debugger;
            sumMablaghTadilAll = 0;
            response.lstresultTadilIndexDtos.forEach(function (noeFb) {
                sumMablaghTadilAll += noeFb.sumMablaghTadil;
            });
            $('#AllTadil-' + SVId).html(formatNumber(sumMablaghTadilAll));

        },
        error: function (response) {
            toastr.error('خطا', 'خطا');
        }
    });
}

function goToPishnahadGhaymat(buId, buType, Title) {

    var Year = $('#HDFYear').val();
    var vardata = new Object();
    vardata.BAId = buId;
    vardata.BAType = buType;
    vardata.Year = parseInt(Year);

    $.ajax({
        type: "POST",
        url: "/BaseInfo/SetViewBag",
        data: JSON.stringify(vardata),
        contentType: "application/json; charset=utf-8",
        dataType: "json",
        success: function (response) {
            info = response.split('_');
            if (info[0] == "OK") {

                $('#spanProjectTitle').html(info[1] + " - " + Title);

                $('#content-body').html('<div class="text-center p-5">در حال بارگذاری...</div>'); // پیام موقت
                $('#content-body').load('/PishnahadGhaymat');
                $('.modal-backdrop.fade.show').remove();
            }
        },
        error: function (response) {
            toastr.error('خطا', 'خطا');
        }
    });

}

function faToEn(str) {
    return str.replace(/[۰-۹]/g, function (d) {
        return d.charCodeAt(0) - 1776;
    });
}

function formatNumber(num) {
    if (num == null) return '';
    return Number(num).toLocaleString('fa-IR'); // یا 'en-US' برای کاما
}

function SooratVaziatClick(Obj) {
    $('.rowSelected').removeClass('rowSelected');
    $(Obj).addClass('rowSelected');
    $('#HDFID').val($(Obj).find("td:nth-child(1)").html());
    $('#HDFBAType').val($(Obj).find("td:nth-child(7)").html());
    $('#HDFYear').val(convertPersianToEnglish($(Obj).find("td:nth-child(6)").html()));
    $('#HDFNoeFB').val($(Obj).find("td:nth-child(8)").html());
    $('#aCurrentProject').html($(Obj).find("td:nth-child(7)").html() + " - " + $(this).find("td:nth-child(3)").html());
}

function goToBarAvordSV(buId, buType, Title) {
    $('#HDFID').val(buId);
    $('#HDFBAType').val(buType);
    goToBarAvord(Title);
}

function OnClickShowTadilIndex(buId, buType, Title) {
    $('#HDFID').val(buId);
    $('#HDFBAType').val(buType);

    $('#HDFBarAvordUserID').val(buId);

    var Year = $('#HDFYear').val();
    var vardata = new Object();
    vardata.BAId = buId;
    vardata.BAType = buType;
    vardata.Year = parseInt(Year);

    $.ajax({
        type: "POST",
        url: "/BaseInfo/SetViewBag",
        data: JSON.stringify(vardata),
        contentType: "application/json; charset=utf-8",
        dataType: "json",
        success: function (response) {
            info = response.split('_');
            if (info[0] == "OK") {

                $('#spanProjectTitle').html(info[1] + " - " + " تعدیل " + Title);

                $('#content-body').html('<div class="text-center p-5">در حال بارگذاری...</div>'); // پیام موقت
                $('#content-body').load('/TadilIndex/ShowTadilIndex');
                $('.modal-backdrop.fade.show').remove();
            }
        },
        error: function (response) {
            toastr.error('خطا', 'خطا');
        }
    });
}

function goToBarAvord(Title) {
    var BAId = $('#HDFID').val();
    var BAType = $('#HDFBAType').val();


    //var NoeFB = $('#HDFNoeFB').val();
    var Year = $('#HDFYear').val();
    var vardata = new Object();
    vardata.BAId = BAId;
    vardata.BAType = BAType;
    vardata.Year = parseInt(Year);
    //vardata.NoeFB = parseInt(NoeFB);
    $.ajax({
        type: "POST",
        url: "/BaseInfo/SetViewBag",
        data: JSON.stringify(vardata),
        contentType: "application/json; charset=utf-8",
        dataType: "json",
        success: function (response) {
            info = response.split('_');
            if (info[0] == "OK") {

                $('#spanProjectTitle').html(info[1] + " - " + Title);

                $('#content-body').html('<div class="text-center p-5">در حال بارگذاری...</div>'); // پیام موقت
                //$('#content-body').load('/Operation/ShowTree');
                $('#content-body').load('/ShowBarAvordUser');
                $('.modal-backdrop.fade.show').remove();
            }
        },
        error: function (response) {
            toastr.error('خطا', 'خطا');
        }
    });
}

function goToBarAvordReport() {
    var BAId = $('#HDFID').val();
    var NoeFB = $('#HDFNoeFB').val();
    var Year = $('#HDFYear').val();
    var vardata = new Object();
    vardata.BAId = BAId;
    vardata.Year = Year;
    vardata.NoeFB = NoeFB;
    $.ajax({
        type: "POST",
        url: "/BaseInfo/SetViewBag",
        data: JSON.stringify(vardata),
        contentType: "application/json; charset=utf-8",
        dataType: "json",
        success: function (response) {
            if (response == "OK")
                window.location.href = '/Operation/ShowTree';
        },
        error: function (response) {
            toastr.error('خطا', 'خطا');
        }
    });
}