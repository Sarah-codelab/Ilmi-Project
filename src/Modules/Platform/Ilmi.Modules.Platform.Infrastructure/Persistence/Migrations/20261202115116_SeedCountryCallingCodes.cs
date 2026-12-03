using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Ilmi.Modules.Platform.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SeedCountryCallingCodes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                schema: "platform",
                table: "country_calling_codes",
                columns: new[] { "id", "calling_code", "example", "is_active", "is_default", "max_length", "min_length", "name_ar", "name_en", "sort_order" },
                values: new object[,]
                {
                    { (short)1, "+966", "512345678", true, true, (byte)9, (byte)9, "المملكة العربية السعودية", "Saudi Arabia", (short)1 },
                    { (short)2, "+93", "701234567", true, false, (byte)9, (byte)9, "أفغانستان", "Afghanistan", (short)2 },
                    { (short)3, "+355", "672123456", true, false, (byte)9, (byte)9, "ألبانيا", "Albania", (short)3 },
                    { (short)4, "+213", "551234567", true, false, (byte)9, (byte)9, "الجزائر", "Algeria", (short)4 },
                    { (short)5, "+1", "6847331234", true, false, (byte)10, (byte)10, "ساموا الأمريكية", "American Samoa", (short)5 },
                    { (short)6, "+376", "312345", true, false, (byte)9, (byte)6, "أندورا", "Andorra", (short)6 },
                    { (short)7, "+244", "923123456", true, false, (byte)9, (byte)9, "أنغولا", "Angola", (short)7 },
                    { (short)8, "+1", "2642351234", true, false, (byte)10, (byte)10, "أنغويلا", "Anguilla", (short)8 },
                    { (short)9, "+1", "2684641234", true, false, (byte)10, (byte)10, "أنتيغوا وبربودا", "Antigua & Barbuda", (short)9 },
                    { (short)10, "+54", "91123456789", true, false, (byte)11, (byte)10, "الأرجنتين", "Argentina", (short)10 },
                    { (short)11, "+374", "77123456", true, false, (byte)8, (byte)8, "أرمينيا", "Armenia", (short)11 },
                    { (short)12, "+297", "5601234", true, false, (byte)7, (byte)7, "أروبا", "Aruba", (short)12 },
                    { (short)13, "+247", "40123", true, false, (byte)5, (byte)5, "جزيرة أسينشيون", "Ascension Island", (short)13 },
                    { (short)14, "+61", "412345678", true, false, (byte)9, (byte)9, "أستراليا", "Australia", (short)14 },
                    { (short)15, "+43", "664123456", true, false, (byte)13, (byte)7, "النمسا", "Austria", (short)15 },
                    { (short)16, "+994", "401234567", true, false, (byte)9, (byte)9, "أذربيجان", "Azerbaijan", (short)16 },
                    { (short)17, "+1", "2423591234", true, false, (byte)10, (byte)10, "جزر البهاما", "Bahamas", (short)17 },
                    { (short)18, "+973", "36001234", true, false, (byte)8, (byte)8, "البحرين", "Bahrain", (short)18 },
                    { (short)19, "+880", "1812345678", true, false, (byte)10, (byte)10, "بنغلاديش", "Bangladesh", (short)19 },
                    { (short)20, "+1", "2462501234", true, false, (byte)10, (byte)10, "بربادوس", "Barbados", (short)20 },
                    { (short)21, "+375", "294911911", true, false, (byte)9, (byte)9, "بيلاروس", "Belarus", (short)21 },
                    { (short)22, "+32", "450001234", true, false, (byte)9, (byte)9, "بلجيكا", "Belgium", (short)22 },
                    { (short)23, "+501", "6221234", true, false, (byte)7, (byte)7, "بليز", "Belize", (short)23 },
                    { (short)24, "+229", "195123456", true, false, (byte)10, (byte)10, "بنين", "Benin", (short)24 },
                    { (short)25, "+1", "4413701234", true, false, (byte)10, (byte)10, "برمودا", "Bermuda", (short)25 },
                    { (short)26, "+975", "17123456", true, false, (byte)8, (byte)8, "بوتان", "Bhutan", (short)26 },
                    { (short)27, "+591", "71234567", true, false, (byte)8, (byte)8, "بوليفيا", "Bolivia", (short)27 },
                    { (short)28, "+387", "61123456", true, false, (byte)9, (byte)8, "البوسنة والهرسك", "Bosnia & Herzegovina", (short)28 },
                    { (short)29, "+267", "71123456", true, false, (byte)8, (byte)8, "بوتسوانا", "Botswana", (short)29 },
                    { (short)30, "+55", "11961234567", true, false, (byte)11, (byte)10, "البرازيل", "Brazil", (short)30 },
                    { (short)31, "+246", "3801234", true, false, (byte)7, (byte)7, "الإقليم البريطاني في المحيط الهندي", "British Indian Ocean Territory", (short)31 },
                    { (short)32, "+1", "2843001234", true, false, (byte)10, (byte)10, "جزر فيرجن البريطانية", "British Virgin Islands", (short)32 },
                    { (short)33, "+673", "7123456", true, false, (byte)7, (byte)7, "بروناي", "Brunei", (short)33 },
                    { (short)34, "+359", "43012345", true, false, (byte)9, (byte)8, "بلغاريا", "Bulgaria", (short)34 },
                    { (short)35, "+226", "70123456", true, false, (byte)8, (byte)8, "بوركينا فاسو", "Burkina Faso", (short)35 },
                    { (short)36, "+257", "79561234", true, false, (byte)8, (byte)8, "بوروندي", "Burundi", (short)36 },
                    { (short)37, "+855", "91234567", true, false, (byte)9, (byte)8, "كمبوديا", "Cambodia", (short)37 },
                    { (short)38, "+237", "671234567", true, false, (byte)9, (byte)9, "الكاميرون", "Cameroon", (short)38 },
                    { (short)39, "+1", "5062345678", true, false, (byte)10, (byte)10, "كندا", "Canada", (short)39 },
                    { (short)40, "+238", "9911234", true, false, (byte)7, (byte)7, "الرأس الأخضر", "Cape Verde", (short)40 },
                    { (short)41, "+599", "3181234", true, false, (byte)7, (byte)7, "هولندا الكاريبية", "Caribbean Netherlands", (short)41 },
                    { (short)42, "+1", "3453231234", true, false, (byte)10, (byte)10, "جزر كايمان", "Cayman Islands", (short)42 },
                    { (short)43, "+236", "70012345", true, false, (byte)8, (byte)8, "جمهورية أفريقيا الوسطى", "Central African Republic", (short)43 },
                    { (short)44, "+235", "63012345", true, false, (byte)8, (byte)8, "تشاد", "Chad", (short)44 },
                    { (short)45, "+56", "221234567", true, false, (byte)9, (byte)9, "تشيلي", "Chile", (short)45 },
                    { (short)46, "+86", "13123456789", true, false, (byte)11, (byte)11, "الصين", "China", (short)46 },
                    { (short)47, "+61", "412345678", true, false, (byte)9, (byte)9, "جزيرة كريسماس", "Christmas Island", (short)47 },
                    { (short)48, "+61", "412345678", true, false, (byte)9, (byte)9, "جزر كوكوس (كيلينغ)", "Cocos (Keeling) Islands", (short)48 },
                    { (short)49, "+57", "3211234567", true, false, (byte)10, (byte)10, "كولومبيا", "Colombia", (short)49 },
                    { (short)50, "+269", "3212345", true, false, (byte)7, (byte)7, "جزر القمر", "Comoros", (short)50 },
                    { (short)51, "+242", "61234567", true, false, (byte)9, (byte)9, "الكونغو - برازافيل", "Congo - Brazzaville", (short)51 },
                    { (short)52, "+243", "991234567", true, false, (byte)9, (byte)7, "الكونغو - كينشاسا", "Congo - Kinshasa", (short)52 },
                    { (short)53, "+682", "71234", true, false, (byte)5, (byte)5, "جزر كوك", "Cook Islands", (short)53 },
                    { (short)54, "+506", "83123456", true, false, (byte)8, (byte)8, "كوستاريكا", "Costa Rica", (short)54 },
                    { (short)55, "+385", "921234567", true, false, (byte)9, (byte)8, "كرواتيا", "Croatia", (short)55 },
                    { (short)56, "+53", "51234567", true, false, (byte)8, (byte)8, "كوبا", "Cuba", (short)56 },
                    { (short)57, "+599", "95181234", true, false, (byte)8, (byte)7, "كوراساو", "Curaçao", (short)57 },
                    { (short)58, "+357", "96123456", true, false, (byte)8, (byte)8, "قبرص", "Cyprus", (short)58 },
                    { (short)59, "+420", "601123456", true, false, (byte)9, (byte)9, "التشيك", "Czechia", (short)59 },
                    { (short)60, "+225", "123456789", true, false, (byte)10, (byte)10, "ساحل العاج", "Côte d’Ivoire", (short)60 },
                    { (short)61, "+45", "34412345", true, false, (byte)8, (byte)8, "الدانمرك", "Denmark", (short)61 },
                    { (short)62, "+253", "77831001", true, false, (byte)8, (byte)8, "جيبوتي", "Djibouti", (short)62 },
                    { (short)63, "+1", "7672251234", true, false, (byte)10, (byte)10, "دومينيكا", "Dominica", (short)63 },
                    { (short)64, "+1", "8092345678", true, false, (byte)10, (byte)10, "جمهورية الدومينيكان", "Dominican Republic", (short)64 },
                    { (short)65, "+593", "991234567", true, false, (byte)9, (byte)9, "الإكوادور", "Ecuador", (short)65 },
                    { (short)66, "+20", "1001234567", true, false, (byte)10, (byte)10, "مصر", "Egypt", (short)66 },
                    { (short)67, "+503", "70123456", true, false, (byte)8, (byte)8, "السلفادور", "El Salvador", (short)67 },
                    { (short)68, "+240", "222123456", true, false, (byte)9, (byte)9, "غينيا الاستوائية", "Equatorial Guinea", (short)68 },
                    { (short)69, "+291", "7123456", true, false, (byte)7, (byte)7, "إريتريا", "Eritrea", (short)69 },
                    { (short)70, "+372", "51234567", true, false, (byte)8, (byte)7, "إستونيا", "Estonia", (short)70 },
                    { (short)71, "+268", "76123456", true, false, (byte)8, (byte)8, "إسواتيني", "Eswatini", (short)71 },
                    { (short)72, "+251", "911234567", true, false, (byte)9, (byte)9, "إثيوبيا", "Ethiopia", (short)72 },
                    { (short)73, "+500", "51234", true, false, (byte)5, (byte)5, "جزر فوكلاند", "Falkland Islands", (short)73 },
                    { (short)74, "+298", "211234", true, false, (byte)6, (byte)6, "جزر فارو", "Faroe Islands", (short)74 },
                    { (short)75, "+679", "7012345", true, false, (byte)7, (byte)7, "فيجي", "Fiji", (short)75 },
                    { (short)76, "+358", "412345678", true, false, (byte)10, (byte)6, "فنلندا", "Finland", (short)76 },
                    { (short)77, "+33", "612345678", true, false, (byte)9, (byte)9, "فرنسا", "France", (short)77 },
                    { (short)78, "+594", "694201234", true, false, (byte)9, (byte)9, "غويانا الفرنسية", "French Guiana", (short)78 },
                    { (short)79, "+689", "87123456", true, false, (byte)8, (byte)8, "بولينيزيا الفرنسية", "French Polynesia", (short)79 },
                    { (short)80, "+241", "6031234", true, false, (byte)8, (byte)7, "الغابون", "Gabon", (short)80 },
                    { (short)81, "+220", "3012345", true, false, (byte)9, (byte)7, "غامبيا", "Gambia", (short)81 },
                    { (short)82, "+995", "555123456", true, false, (byte)9, (byte)9, "جورجيا", "Georgia", (short)82 },
                    { (short)83, "+49", "15123456789", true, false, (byte)11, (byte)10, "ألمانيا", "Germany", (short)83 },
                    { (short)84, "+233", "231234567", true, false, (byte)9, (byte)9, "غانا", "Ghana", (short)84 },
                    { (short)85, "+350", "57123456", true, false, (byte)8, (byte)8, "جبل طارق", "Gibraltar", (short)85 },
                    { (short)86, "+30", "6912345678", true, false, (byte)10, (byte)10, "اليونان", "Greece", (short)86 },
                    { (short)87, "+299", "221234", true, false, (byte)6, (byte)6, "غرينلاند", "Greenland", (short)87 },
                    { (short)88, "+1", "4734031234", true, false, (byte)10, (byte)10, "غرينادا", "Grenada", (short)88 },
                    { (short)89, "+590", "690001234", true, false, (byte)9, (byte)9, "غوادلوب", "Guadeloupe", (short)89 },
                    { (short)90, "+1", "6713001234", true, false, (byte)10, (byte)10, "غوام", "Guam", (short)90 },
                    { (short)91, "+502", "51234567", true, false, (byte)8, (byte)8, "غواتيمالا", "Guatemala", (short)91 },
                    { (short)92, "+44", "7781123456", true, false, (byte)10, (byte)10, "غيرنزي", "Guernsey", (short)92 },
                    { (short)93, "+224", "601123456", true, false, (byte)9, (byte)9, "غينيا", "Guinea", (short)93 },
                    { (short)94, "+245", "955012345", true, false, (byte)9, (byte)9, "غينيا بيساو", "Guinea-Bissau", (short)94 },
                    { (short)95, "+592", "6091234", true, false, (byte)7, (byte)7, "غيانا", "Guyana", (short)95 },
                    { (short)96, "+509", "34101234", true, false, (byte)8, (byte)8, "هايتي", "Haiti", (short)96 },
                    { (short)97, "+504", "91234567", true, false, (byte)8, (byte)8, "هندوراس", "Honduras", (short)97 },
                    { (short)98, "+852", "51234567", true, false, (byte)8, (byte)8, "هونغ كونغ الصينية (منطقة إدارية خاصة)", "Hong Kong SAR China", (short)98 },
                    { (short)99, "+36", "201234567", true, false, (byte)9, (byte)9, "هنغاريا", "Hungary", (short)99 },
                    { (short)100, "+354", "6111234", true, false, (byte)9, (byte)7, "آيسلندا", "Iceland", (short)100 },
                    { (short)101, "+91", "8123456789", true, false, (byte)10, (byte)10, "الهند", "India", (short)101 },
                    { (short)102, "+62", "812345678", true, false, (byte)12, (byte)9, "إندونيسيا", "Indonesia", (short)102 },
                    { (short)103, "+98", "9123456789", true, false, (byte)10, (byte)10, "إيران", "Iran", (short)103 },
                    { (short)104, "+964", "7912345678", true, false, (byte)10, (byte)10, "العراق", "Iraq", (short)104 },
                    { (short)105, "+353", "850123456", true, false, (byte)9, (byte)9, "أيرلندا", "Ireland", (short)105 },
                    { (short)106, "+44", "7924123456", true, false, (byte)10, (byte)10, "جزيرة مان", "Isle of Man", (short)106 },
                    { (short)107, "+972", "502345678", true, false, (byte)9, (byte)9, "إسرائيل", "Israel", (short)107 },
                    { (short)108, "+39", "3123456789", true, false, (byte)10, (byte)9, "إيطاليا", "Italy", (short)108 },
                    { (short)109, "+1", "8762101234", true, false, (byte)10, (byte)10, "جامايكا", "Jamaica", (short)109 },
                    { (short)110, "+81", "9012345678", true, false, (byte)10, (byte)10, "اليابان", "Japan", (short)110 },
                    { (short)111, "+44", "7797712345", true, false, (byte)10, (byte)10, "جيرسي", "Jersey", (short)111 },
                    { (short)112, "+962", "790123456", true, false, (byte)9, (byte)9, "الأردن", "Jordan", (short)112 },
                    { (short)113, "+7", "7710009998", true, false, (byte)10, (byte)10, "كازاخستان", "Kazakhstan", (short)113 },
                    { (short)114, "+254", "712123456", true, false, (byte)9, (byte)9, "كينيا", "Kenya", (short)114 },
                    { (short)115, "+686", "72001234", true, false, (byte)8, (byte)8, "كيريباتي", "Kiribati", (short)115 },
                    { (short)116, "+383", "43201234", true, false, (byte)8, (byte)8, "كوسوفو", "Kosovo", (short)116 },
                    { (short)117, "+965", "50012345", true, false, (byte)8, (byte)8, "الكويت", "Kuwait", (short)117 },
                    { (short)118, "+996", "700123456", true, false, (byte)9, (byte)9, "قيرغيزستان", "Kyrgyzstan", (short)118 },
                    { (short)119, "+856", "2023123456", true, false, (byte)10, (byte)9, "لاوس", "Laos", (short)119 },
                    { (short)120, "+371", "21234567", true, false, (byte)8, (byte)8, "لاتفيا", "Latvia", (short)120 },
                    { (short)121, "+961", "71123456", true, false, (byte)8, (byte)7, "لبنان", "Lebanon", (short)121 },
                    { (short)122, "+266", "50123456", true, false, (byte)8, (byte)8, "ليسوتو", "Lesotho", (short)122 },
                    { (short)123, "+231", "770123456", true, false, (byte)9, (byte)7, "ليبيريا", "Liberia", (short)123 },
                    { (short)124, "+218", "912345678", true, false, (byte)9, (byte)9, "ليبيا", "Libya", (short)124 },
                    { (short)125, "+423", "660234567", true, false, (byte)9, (byte)7, "ليختنشتاين", "Liechtenstein", (short)125 },
                    { (short)126, "+370", "61234567", true, false, (byte)8, (byte)8, "ليتوانيا", "Lithuania", (short)126 },
                    { (short)127, "+352", "628123456", true, false, (byte)9, (byte)9, "لوكسمبورغ", "Luxembourg", (short)127 },
                    { (short)128, "+853", "66123456", true, false, (byte)8, (byte)8, "منطقة ماكاو الإدارية الخاصة", "Macao SAR China", (short)128 },
                    { (short)129, "+261", "321234567", true, false, (byte)9, (byte)9, "مدغشقر", "Madagascar", (short)129 },
                    { (short)130, "+265", "991234567", true, false, (byte)9, (byte)9, "ملاوي", "Malawi", (short)130 },
                    { (short)131, "+60", "123456789", true, false, (byte)10, (byte)9, "ماليزيا", "Malaysia", (short)131 },
                    { (short)132, "+960", "7712345", true, false, (byte)7, (byte)7, "جزر المالديف", "Maldives", (short)132 },
                    { (short)133, "+223", "65012345", true, false, (byte)8, (byte)8, "مالي", "Mali", (short)133 },
                    { (short)134, "+356", "96961234", true, false, (byte)8, (byte)8, "مالطا", "Malta", (short)134 },
                    { (short)135, "+692", "2351234", true, false, (byte)7, (byte)7, "جزر مارشال", "Marshall Islands", (short)135 },
                    { (short)136, "+596", "696201234", true, false, (byte)9, (byte)9, "جزر المارتينيك", "Martinique", (short)136 },
                    { (short)137, "+222", "22123456", true, false, (byte)8, (byte)8, "موريتانيا", "Mauritania", (short)137 },
                    { (short)138, "+230", "52512345", true, false, (byte)8, (byte)8, "موريشيوس", "Mauritius", (short)138 },
                    { (short)139, "+262", "639012345", true, false, (byte)9, (byte)9, "مايوت", "Mayotte", (short)139 },
                    { (short)140, "+52", "2221234567", true, false, (byte)10, (byte)10, "المكسيك", "Mexico", (short)140 },
                    { (short)141, "+691", "3501234", true, false, (byte)7, (byte)7, "ميكرونيزيا", "Micronesia", (short)141 },
                    { (short)142, "+373", "62112345", true, false, (byte)8, (byte)8, "مولدوفا", "Moldova", (short)142 },
                    { (short)143, "+377", "612345678", true, false, (byte)9, (byte)8, "موناكو", "Monaco", (short)143 },
                    { (short)144, "+976", "88123456", true, false, (byte)8, (byte)8, "منغوليا", "Mongolia", (short)144 },
                    { (short)145, "+382", "60123456", true, false, (byte)8, (byte)8, "الجبل الأسود", "Montenegro", (short)145 },
                    { (short)146, "+1", "6644923456", true, false, (byte)10, (byte)10, "مونتسرات", "Montserrat", (short)146 },
                    { (short)147, "+212", "650123456", true, false, (byte)9, (byte)9, "المغرب", "Morocco", (short)147 },
                    { (short)148, "+258", "821234567", true, false, (byte)9, (byte)9, "موزمبيق", "Mozambique", (short)148 },
                    { (short)149, "+95", "92123456", true, false, (byte)10, (byte)7, "ميانمار (بورما)", "Myanmar (Burma)", (short)149 },
                    { (short)150, "+264", "811234567", true, false, (byte)9, (byte)9, "ناميبيا", "Namibia", (short)150 },
                    { (short)151, "+674", "5551234", true, false, (byte)7, (byte)7, "ناورو", "Nauru", (short)151 },
                    { (short)152, "+977", "9841234567", true, false, (byte)10, (byte)10, "نيبال", "Nepal", (short)152 },
                    { (short)153, "+31", "612345678", true, false, (byte)11, (byte)9, "هولندا", "Netherlands", (short)153 },
                    { (short)154, "+687", "751234", true, false, (byte)6, (byte)6, "كاليدونيا الجديدة", "New Caledonia", (short)154 },
                    { (short)155, "+64", "211234567", true, false, (byte)10, (byte)8, "نيوزيلندا", "New Zealand", (short)155 },
                    { (short)156, "+505", "81234567", true, false, (byte)8, (byte)8, "نيكاراغوا", "Nicaragua", (short)156 },
                    { (short)157, "+227", "93123456", true, false, (byte)8, (byte)8, "النيجر", "Niger", (short)157 },
                    { (short)158, "+234", "8021234567", true, false, (byte)10, (byte)10, "نيجيريا", "Nigeria", (short)158 },
                    { (short)159, "+683", "8884012", true, false, (byte)7, (byte)4, "نيوي", "Niue", (short)159 },
                    { (short)160, "+672", "381234", true, false, (byte)6, (byte)6, "جزيرة نورفولك", "Norfolk Island", (short)160 },
                    { (short)161, "+850", "1921234567", true, false, (byte)10, (byte)10, "كوريا الشمالية", "North Korea", (short)161 },
                    { (short)162, "+389", "72345678", true, false, (byte)8, (byte)8, "مقدونيا الشمالية", "North Macedonia", (short)162 },
                    { (short)163, "+1", "6702345678", true, false, (byte)10, (byte)10, "جزر ماريانا الشمالية", "Northern Mariana Islands", (short)163 },
                    { (short)164, "+47", "40612345", true, false, (byte)8, (byte)8, "النرويج", "Norway", (short)164 },
                    { (short)165, "+968", "92123456", true, false, (byte)8, (byte)8, "عُمان", "Oman", (short)165 },
                    { (short)166, "+92", "3012345678", true, false, (byte)10, (byte)10, "باكستان", "Pakistan", (short)166 },
                    { (short)167, "+680", "6201234", true, false, (byte)7, (byte)7, "بالاو", "Palau", (short)167 },
                    { (short)168, "+970", "599123456", true, false, (byte)9, (byte)9, "الأراضي الفلسطينية", "Palestinian Territories", (short)168 },
                    { (short)169, "+507", "61234567", true, false, (byte)8, (byte)7, "بنما", "Panama", (short)169 },
                    { (short)170, "+675", "70123456", true, false, (byte)8, (byte)8, "بابوا غينيا الجديدة", "Papua New Guinea", (short)170 },
                    { (short)171, "+595", "961456789", true, false, (byte)9, (byte)9, "باراغواي", "Paraguay", (short)171 },
                    { (short)172, "+51", "912345678", true, false, (byte)9, (byte)9, "بيرو", "Peru", (short)172 },
                    { (short)173, "+63", "9051234567", true, false, (byte)10, (byte)10, "الفلبين", "Philippines", (short)173 },
                    { (short)174, "+48", "512345678", true, false, (byte)9, (byte)9, "بولندا", "Poland", (short)174 },
                    { (short)175, "+351", "912345678", true, false, (byte)9, (byte)9, "البرتغال", "Portugal", (short)175 },
                    { (short)176, "+1", "7872345678", true, false, (byte)10, (byte)10, "بورتوريكو", "Puerto Rico", (short)176 },
                    { (short)177, "+974", "33123456", true, false, (byte)8, (byte)8, "قطر", "Qatar", (short)177 },
                    { (short)178, "+40", "712034567", true, false, (byte)9, (byte)9, "رومانيا", "Romania", (short)178 },
                    { (short)179, "+7", "9123456789", true, false, (byte)10, (byte)10, "روسيا", "Russia", (short)179 },
                    { (short)180, "+250", "720123456", true, false, (byte)9, (byte)9, "رواندا", "Rwanda", (short)180 },
                    { (short)181, "+262", "692123456", true, false, (byte)9, (byte)9, "روينيون", "Réunion", (short)181 },
                    { (short)182, "+685", "7212345", true, false, (byte)10, (byte)7, "ساموا", "Samoa", (short)182 },
                    { (short)183, "+378", "66661212", true, false, (byte)8, (byte)8, "سان مارينو", "San Marino", (short)183 },
                    { (short)184, "+221", "701234567", true, false, (byte)9, (byte)9, "السنغال", "Senegal", (short)184 },
                    { (short)185, "+381", "601234567", true, false, (byte)10, (byte)8, "صربيا", "Serbia", (short)185 },
                    { (short)186, "+248", "2510123", true, false, (byte)7, (byte)7, "سيشل", "Seychelles", (short)186 },
                    { (short)187, "+232", "25123456", true, false, (byte)8, (byte)8, "سيراليون", "Sierra Leone", (short)187 },
                    { (short)188, "+65", "81234567", true, false, (byte)8, (byte)8, "سنغافورة", "Singapore", (short)188 },
                    { (short)189, "+1", "7215205678", true, false, (byte)10, (byte)10, "سانت مارتن", "Sint Maarten", (short)189 },
                    { (short)190, "+421", "912123456", true, false, (byte)9, (byte)9, "سلوفاكيا", "Slovakia", (short)190 },
                    { (short)191, "+386", "31234567", true, false, (byte)8, (byte)8, "سلوفينيا", "Slovenia", (short)191 },
                    { (short)192, "+677", "7421234", true, false, (byte)7, (byte)5, "جزر سليمان", "Solomon Islands", (short)192 },
                    { (short)193, "+252", "71123456", true, false, (byte)9, (byte)7, "الصومال", "Somalia", (short)193 },
                    { (short)194, "+27", "711234567", true, false, (byte)9, (byte)5, "جنوب أفريقيا", "South Africa", (short)194 },
                    { (short)195, "+82", "1020000000", true, false, (byte)10, (byte)9, "كوريا الجنوبية", "South Korea", (short)195 },
                    { (short)196, "+211", "977123456", true, false, (byte)9, (byte)9, "جنوب السودان", "South Sudan", (short)196 },
                    { (short)197, "+34", "612345678", true, false, (byte)9, (byte)9, "إسبانيا", "Spain", (short)197 },
                    { (short)198, "+94", "712345678", true, false, (byte)9, (byte)9, "سريلانكا", "Sri Lanka", (short)198 },
                    { (short)199, "+590", "690001234", true, false, (byte)9, (byte)9, "سان بارتليمي", "St. Barthélemy", (short)199 },
                    { (short)200, "+290", "51234", true, false, (byte)5, (byte)5, "سانت هيلينا", "St. Helena, Ascension & Tristan da Cunha", (short)200 },
                    { (short)201, "+1", "8697652917", true, false, (byte)10, (byte)10, "سانت كيتس ونيفيس", "St. Kitts & Nevis", (short)201 },
                    { (short)202, "+1", "7582845678", true, false, (byte)10, (byte)10, "سانت لوسيا", "St. Lucia", (short)202 },
                    { (short)203, "+590", "690001234", true, false, (byte)9, (byte)9, "سان مارتن", "St. Martin", (short)203 },
                    { (short)204, "+508", "551234", true, false, (byte)9, (byte)6, "سان بيير ومكويلون", "St. Pierre & Miquelon", (short)204 },
                    { (short)205, "+1", "7844301234", true, false, (byte)10, (byte)10, "سانت فنسنت وجزر غرينادين", "St. Vincent & Grenadines", (short)205 },
                    { (short)206, "+249", "911231234", true, false, (byte)9, (byte)9, "السودان", "Sudan", (short)206 },
                    { (short)207, "+597", "7412345", true, false, (byte)7, (byte)7, "سورينام", "Suriname", (short)207 },
                    { (short)208, "+47", "41234567", true, false, (byte)8, (byte)8, "سفالبارد وجان ماين", "Svalbard & Jan Mayen", (short)208 },
                    { (short)209, "+46", "701234567", true, false, (byte)9, (byte)9, "السويد", "Sweden", (short)209 },
                    { (short)210, "+41", "781234567", true, false, (byte)9, (byte)9, "سويسرا", "Switzerland", (short)210 },
                    { (short)211, "+963", "944567890", true, false, (byte)9, (byte)9, "سوريا", "Syria", (short)211 },
                    { (short)212, "+239", "9812345", true, false, (byte)7, (byte)7, "ساو تومي وبرينسيبي", "São Tomé & Príncipe", (short)212 },
                    { (short)213, "+886", "912345678", true, false, (byte)9, (byte)9, "تايوان", "Taiwan", (short)213 },
                    { (short)214, "+992", "917123456", true, false, (byte)9, (byte)9, "طاجيكستان", "Tajikistan", (short)214 },
                    { (short)215, "+255", "621234567", true, false, (byte)9, (byte)9, "تنزانيا", "Tanzania", (short)215 },
                    { (short)216, "+66", "812345678", true, false, (byte)9, (byte)9, "تايلاند", "Thailand", (short)216 },
                    { (short)217, "+670", "77212345", true, false, (byte)8, (byte)8, "تيمور - ليشتي", "Timor-Leste", (short)217 },
                    { (short)218, "+228", "90112345", true, false, (byte)8, (byte)8, "توغو", "Togo", (short)218 },
                    { (short)219, "+690", "7290", true, false, (byte)7, (byte)4, "توكيلاو", "Tokelau", (short)219 },
                    { (short)220, "+676", "7715123", true, false, (byte)7, (byte)7, "تونغا", "Tonga", (short)220 },
                    { (short)221, "+1", "8682911234", true, false, (byte)10, (byte)10, "ترينيداد وتوباغو", "Trinidad & Tobago", (short)221 },
                    { (short)222, "+290", "8999", true, false, (byte)4, (byte)4, "تريستان دا كونا", "Tristan da Cunha", (short)222 },
                    { (short)223, "+216", "20123456", true, false, (byte)8, (byte)8, "تونس", "Tunisia", (short)223 },
                    { (short)224, "+993", "66123456", true, false, (byte)8, (byte)8, "تركمانستان", "Turkmenistan", (short)224 },
                    { (short)225, "+1", "6492311234", true, false, (byte)10, (byte)10, "جزر توركس وكايكوس", "Turks & Caicos Islands", (short)225 },
                    { (short)226, "+688", "901234", true, false, (byte)7, (byte)6, "توفالو", "Tuvalu", (short)226 },
                    { (short)227, "+90", "5012345678", true, false, (byte)10, (byte)10, "تركيا", "Türkiye", (short)227 },
                    { (short)228, "+1", "3406421234", true, false, (byte)10, (byte)10, "جزر فيرجن الأمريكية", "U.S. Virgin Islands", (short)228 },
                    { (short)229, "+256", "712345678", true, false, (byte)9, (byte)9, "أوغندا", "Uganda", (short)229 },
                    { (short)230, "+380", "501234567", true, false, (byte)9, (byte)9, "أوكرانيا", "Ukraine", (short)230 },
                    { (short)231, "+971", "501234567", true, false, (byte)9, (byte)9, "الإمارات العربية المتحدة", "United Arab Emirates", (short)231 },
                    { (short)232, "+44", "7400123456", true, false, (byte)10, (byte)10, "المملكة المتحدة", "United Kingdom", (short)232 },
                    { (short)233, "+1", "2015550123", true, false, (byte)10, (byte)10, "الولايات المتحدة", "United States", (short)233 },
                    { (short)234, "+598", "94231234", true, false, (byte)8, (byte)8, "أورغواي", "Uruguay", (short)234 },
                    { (short)235, "+998", "912345678", true, false, (byte)9, (byte)9, "أوزبكستان", "Uzbekistan", (short)235 },
                    { (short)236, "+678", "5912345", true, false, (byte)7, (byte)7, "فانواتو", "Vanuatu", (short)236 },
                    { (short)237, "+39", "3123456789", true, false, (byte)10, (byte)9, "الفاتيكان", "Vatican City", (short)237 },
                    { (short)238, "+58", "4121234567", true, false, (byte)10, (byte)10, "فنزويلا", "Venezuela", (short)238 },
                    { (short)239, "+84", "912345678", true, false, (byte)9, (byte)9, "فيتنام", "Vietnam", (short)239 },
                    { (short)240, "+681", "821234", true, false, (byte)6, (byte)6, "جزر والس وفوتونا", "Wallis & Futuna", (short)240 },
                    { (short)241, "+212", "650123456", true, false, (byte)9, (byte)9, "الصحراء الغربية", "Western Sahara", (short)241 },
                    { (short)242, "+967", "712345678", true, false, (byte)9, (byte)9, "اليمن", "Yemen", (short)242 },
                    { (short)243, "+260", "955123456", true, false, (byte)9, (byte)9, "زامبيا", "Zambia", (short)243 },
                    { (short)244, "+263", "712345678", true, false, (byte)9, (byte)9, "زيمبابوي", "Zimbabwe", (short)244 },
                    { (short)245, "+358", "412345678", true, false, (byte)10, (byte)6, "جزر آلاند", "Åland Islands", (short)245 }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)1);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)2);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)3);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)4);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)5);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)6);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)7);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)8);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)9);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)10);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)11);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)12);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)13);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)14);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)15);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)16);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)17);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)18);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)19);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)20);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)21);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)22);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)23);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)24);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)25);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)26);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)27);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)28);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)29);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)30);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)31);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)32);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)33);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)34);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)35);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)36);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)37);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)38);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)39);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)40);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)41);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)42);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)43);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)44);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)45);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)46);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)47);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)48);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)49);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)50);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)51);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)52);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)53);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)54);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)55);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)56);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)57);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)58);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)59);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)60);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)61);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)62);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)63);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)64);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)65);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)66);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)67);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)68);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)69);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)70);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)71);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)72);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)73);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)74);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)75);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)76);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)77);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)78);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)79);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)80);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)81);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)82);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)83);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)84);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)85);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)86);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)87);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)88);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)89);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)90);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)91);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)92);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)93);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)94);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)95);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)96);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)97);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)98);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)99);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)100);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)101);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)102);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)103);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)104);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)105);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)106);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)107);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)108);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)109);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)110);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)111);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)112);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)113);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)114);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)115);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)116);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)117);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)118);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)119);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)120);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)121);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)122);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)123);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)124);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)125);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)126);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)127);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)128);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)129);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)130);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)131);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)132);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)133);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)134);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)135);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)136);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)137);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)138);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)139);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)140);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)141);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)142);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)143);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)144);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)145);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)146);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)147);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)148);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)149);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)150);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)151);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)152);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)153);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)154);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)155);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)156);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)157);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)158);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)159);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)160);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)161);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)162);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)163);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)164);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)165);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)166);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)167);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)168);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)169);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)170);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)171);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)172);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)173);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)174);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)175);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)176);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)177);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)178);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)179);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)180);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)181);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)182);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)183);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)184);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)185);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)186);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)187);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)188);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)189);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)190);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)191);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)192);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)193);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)194);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)195);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)196);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)197);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)198);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)199);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)200);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)201);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)202);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)203);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)204);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)205);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)206);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)207);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)208);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)209);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)210);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)211);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)212);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)213);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)214);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)215);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)216);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)217);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)218);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)219);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)220);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)221);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)222);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)223);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)224);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)225);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)226);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)227);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)228);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)229);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)230);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)231);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)232);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)233);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)234);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)235);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)236);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)237);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)238);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)239);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)240);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)241);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)242);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)243);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)244);

            migrationBuilder.DeleteData(
                schema: "platform",
                table: "country_calling_codes",
                keyColumn: "id",
                keyValue: (short)245);
        }
    }
}
