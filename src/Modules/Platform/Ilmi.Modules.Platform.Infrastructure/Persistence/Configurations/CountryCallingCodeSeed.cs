using Ilmi.Modules.Platform.Domain.Entities;

namespace Ilmi.Modules.Platform.Infrastructure.Persistence.Configurations;

/// <summary>
/// Seed for platform.country_calling_codes: every country and territory that has its own ISO 3166 region and an assigned
/// international calling code (ITU-T E.164), 245 rows, including the territories that share a code with another country
/// (+1 is shared by 25 regions, +44 by four, +7 by two, and so on). A code is therefore NOT unique; the name is.
/// <list type="bullet">
/// <item>Calling codes, national mobile number lengths and example numbers: Google libphonenumber metadata
/// (Python port <c>phonenumbers</c> 9.0.44), which tracks the ITU assignments and the national numbering plans. Lengths are the
/// possible lengths of a MOBILE national number (falling back to the general description); min/max is the shortest/longest.</item>
/// <item>English and Arabic names: Unicode CLDR 49 territory names (via Babel 2.19.0).</item>
/// <item>Ids: Saudi Arabia = 1 (the SRS default, <c>is_default</c>), then alphabetical by English name from 2. <c>sort_order</c> = id.
/// <b>Ids are stored by other modules and must never change</b>; a new country gets the next free id, an existing row is never
/// renumbered. The SRS list DDL03 (63 countries) is not in the repository, so its row numbers could not be reused.</item>
/// <item>Not included: non-geographic codes (+800, +808, +870, +878, +881, +882, +883, +888, +979) and Antarctica (no own code).</item>
/// </list>
/// Every row is active. Deactivate (is_active = 0) in a later migration rather than deleting.
/// </summary>
internal static class CountryCallingCodeSeed
{
    public static readonly IReadOnlyList<CountryCallingCode> All =
    [
        new(1, "Saudi Arabia", "المملكة العربية السعودية", "+966", 9, 9, "512345678", true, 1),   // SA
        new(2, "Afghanistan", "أفغانستان", "+93", 9, 9, "701234567", false, 2),   // AF
        new(3, "Albania", "ألبانيا", "+355", 9, 9, "672123456", false, 3),   // AL
        new(4, "Algeria", "الجزائر", "+213", 9, 9, "551234567", false, 4),   // DZ
        new(5, "American Samoa", "ساموا الأمريكية", "+1", 10, 10, "6847331234", false, 5),   // AS
        new(6, "Andorra", "أندورا", "+376", 6, 9, "312345", false, 6),   // AD
        new(7, "Angola", "أنغولا", "+244", 9, 9, "923123456", false, 7),   // AO
        new(8, "Anguilla", "أنغويلا", "+1", 10, 10, "2642351234", false, 8),   // AI
        new(9, "Antigua & Barbuda", "أنتيغوا وبربودا", "+1", 10, 10, "2684641234", false, 9),   // AG
        new(10, "Argentina", "الأرجنتين", "+54", 10, 11, "91123456789", false, 10),   // AR
        new(11, "Armenia", "أرمينيا", "+374", 8, 8, "77123456", false, 11),   // AM
        new(12, "Aruba", "أروبا", "+297", 7, 7, "5601234", false, 12),   // AW
        new(13, "Ascension Island", "جزيرة أسينشيون", "+247", 5, 5, "40123", false, 13),   // AC
        new(14, "Australia", "أستراليا", "+61", 9, 9, "412345678", false, 14),   // AU
        new(15, "Austria", "النمسا", "+43", 7, 13, "664123456", false, 15),   // AT
        new(16, "Azerbaijan", "أذربيجان", "+994", 9, 9, "401234567", false, 16),   // AZ
        new(17, "Bahamas", "جزر البهاما", "+1", 10, 10, "2423591234", false, 17),   // BS
        new(18, "Bahrain", "البحرين", "+973", 8, 8, "36001234", false, 18),   // BH
        new(19, "Bangladesh", "بنغلاديش", "+880", 10, 10, "1812345678", false, 19),   // BD
        new(20, "Barbados", "بربادوس", "+1", 10, 10, "2462501234", false, 20),   // BB
        new(21, "Belarus", "بيلاروس", "+375", 9, 9, "294911911", false, 21),   // BY
        new(22, "Belgium", "بلجيكا", "+32", 9, 9, "450001234", false, 22),   // BE
        new(23, "Belize", "بليز", "+501", 7, 7, "6221234", false, 23),   // BZ
        new(24, "Benin", "بنين", "+229", 10, 10, "195123456", false, 24),   // BJ
        new(25, "Bermuda", "برمودا", "+1", 10, 10, "4413701234", false, 25),   // BM
        new(26, "Bhutan", "بوتان", "+975", 8, 8, "17123456", false, 26),   // BT
        new(27, "Bolivia", "بوليفيا", "+591", 8, 8, "71234567", false, 27),   // BO
        new(28, "Bosnia & Herzegovina", "البوسنة والهرسك", "+387", 8, 9, "61123456", false, 28),   // BA
        new(29, "Botswana", "بوتسوانا", "+267", 8, 8, "71123456", false, 29),   // BW
        new(30, "Brazil", "البرازيل", "+55", 10, 11, "11961234567", false, 30),   // BR
        new(31, "British Indian Ocean Territory", "الإقليم البريطاني في المحيط الهندي", "+246", 7, 7, "3801234", false, 31),   // IO
        new(32, "British Virgin Islands", "جزر فيرجن البريطانية", "+1", 10, 10, "2843001234", false, 32),   // VG
        new(33, "Brunei", "بروناي", "+673", 7, 7, "7123456", false, 33),   // BN
        new(34, "Bulgaria", "بلغاريا", "+359", 8, 9, "43012345", false, 34),   // BG
        new(35, "Burkina Faso", "بوركينا فاسو", "+226", 8, 8, "70123456", false, 35),   // BF
        new(36, "Burundi", "بوروندي", "+257", 8, 8, "79561234", false, 36),   // BI
        new(37, "Cambodia", "كمبوديا", "+855", 8, 9, "91234567", false, 37),   // KH
        new(38, "Cameroon", "الكاميرون", "+237", 9, 9, "671234567", false, 38),   // CM
        new(39, "Canada", "كندا", "+1", 10, 10, "5062345678", false, 39),   // CA
        new(40, "Cape Verde", "الرأس الأخضر", "+238", 7, 7, "9911234", false, 40),   // CV
        new(41, "Caribbean Netherlands", "هولندا الكاريبية", "+599", 7, 7, "3181234", false, 41),   // BQ
        new(42, "Cayman Islands", "جزر كايمان", "+1", 10, 10, "3453231234", false, 42),   // KY
        new(43, "Central African Republic", "جمهورية أفريقيا الوسطى", "+236", 8, 8, "70012345", false, 43),   // CF
        new(44, "Chad", "تشاد", "+235", 8, 8, "63012345", false, 44),   // TD
        new(45, "Chile", "تشيلي", "+56", 9, 9, "221234567", false, 45),   // CL
        new(46, "China", "الصين", "+86", 11, 11, "13123456789", false, 46),   // CN
        new(47, "Christmas Island", "جزيرة كريسماس", "+61", 9, 9, "412345678", false, 47),   // CX
        new(48, "Cocos (Keeling) Islands", "جزر كوكوس (كيلينغ)", "+61", 9, 9, "412345678", false, 48),   // CC
        new(49, "Colombia", "كولومبيا", "+57", 10, 10, "3211234567", false, 49),   // CO
        new(50, "Comoros", "جزر القمر", "+269", 7, 7, "3212345", false, 50),   // KM
        new(51, "Congo - Brazzaville", "الكونغو - برازافيل", "+242", 9, 9, "61234567", false, 51),   // CG
        new(52, "Congo - Kinshasa", "الكونغو - كينشاسا", "+243", 7, 9, "991234567", false, 52),   // CD
        new(53, "Cook Islands", "جزر كوك", "+682", 5, 5, "71234", false, 53),   // CK
        new(54, "Costa Rica", "كوستاريكا", "+506", 8, 8, "83123456", false, 54),   // CR
        new(55, "Croatia", "كرواتيا", "+385", 8, 9, "921234567", false, 55),   // HR
        new(56, "Cuba", "كوبا", "+53", 8, 8, "51234567", false, 56),   // CU
        new(57, "Curaçao", "كوراساو", "+599", 7, 8, "95181234", false, 57),   // CW
        new(58, "Cyprus", "قبرص", "+357", 8, 8, "96123456", false, 58),   // CY
        new(59, "Czechia", "التشيك", "+420", 9, 9, "601123456", false, 59),   // CZ
        new(60, "Côte d’Ivoire", "ساحل العاج", "+225", 10, 10, "123456789", false, 60),   // CI
        new(61, "Denmark", "الدانمرك", "+45", 8, 8, "34412345", false, 61),   // DK
        new(62, "Djibouti", "جيبوتي", "+253", 8, 8, "77831001", false, 62),   // DJ
        new(63, "Dominica", "دومينيكا", "+1", 10, 10, "7672251234", false, 63),   // DM
        new(64, "Dominican Republic", "جمهورية الدومينيكان", "+1", 10, 10, "8092345678", false, 64),   // DO
        new(65, "Ecuador", "الإكوادور", "+593", 9, 9, "991234567", false, 65),   // EC
        new(66, "Egypt", "مصر", "+20", 10, 10, "1001234567", false, 66),   // EG
        new(67, "El Salvador", "السلفادور", "+503", 8, 8, "70123456", false, 67),   // SV
        new(68, "Equatorial Guinea", "غينيا الاستوائية", "+240", 9, 9, "222123456", false, 68),   // GQ
        new(69, "Eritrea", "إريتريا", "+291", 7, 7, "7123456", false, 69),   // ER
        new(70, "Estonia", "إستونيا", "+372", 7, 8, "51234567", false, 70),   // EE
        new(71, "Eswatini", "إسواتيني", "+268", 8, 8, "76123456", false, 71),   // SZ
        new(72, "Ethiopia", "إثيوبيا", "+251", 9, 9, "911234567", false, 72),   // ET
        new(73, "Falkland Islands", "جزر فوكلاند", "+500", 5, 5, "51234", false, 73),   // FK
        new(74, "Faroe Islands", "جزر فارو", "+298", 6, 6, "211234", false, 74),   // FO
        new(75, "Fiji", "فيجي", "+679", 7, 7, "7012345", false, 75),   // FJ
        new(76, "Finland", "فنلندا", "+358", 6, 10, "412345678", false, 76),   // FI
        new(77, "France", "فرنسا", "+33", 9, 9, "612345678", false, 77),   // FR
        new(78, "French Guiana", "غويانا الفرنسية", "+594", 9, 9, "694201234", false, 78),   // GF
        new(79, "French Polynesia", "بولينيزيا الفرنسية", "+689", 8, 8, "87123456", false, 79),   // PF
        new(80, "Gabon", "الغابون", "+241", 7, 8, "6031234", false, 80),   // GA
        new(81, "Gambia", "غامبيا", "+220", 7, 9, "3012345", false, 81),   // GM
        new(82, "Georgia", "جورجيا", "+995", 9, 9, "555123456", false, 82),   // GE
        new(83, "Germany", "ألمانيا", "+49", 10, 11, "15123456789", false, 83),   // DE
        new(84, "Ghana", "غانا", "+233", 9, 9, "231234567", false, 84),   // GH
        new(85, "Gibraltar", "جبل طارق", "+350", 8, 8, "57123456", false, 85),   // GI
        new(86, "Greece", "اليونان", "+30", 10, 10, "6912345678", false, 86),   // GR
        new(87, "Greenland", "غرينلاند", "+299", 6, 6, "221234", false, 87),   // GL
        new(88, "Grenada", "غرينادا", "+1", 10, 10, "4734031234", false, 88),   // GD
        new(89, "Guadeloupe", "غوادلوب", "+590", 9, 9, "690001234", false, 89),   // GP
        new(90, "Guam", "غوام", "+1", 10, 10, "6713001234", false, 90),   // GU
        new(91, "Guatemala", "غواتيمالا", "+502", 8, 8, "51234567", false, 91),   // GT
        new(92, "Guernsey", "غيرنزي", "+44", 10, 10, "7781123456", false, 92),   // GG
        new(93, "Guinea", "غينيا", "+224", 9, 9, "601123456", false, 93),   // GN
        new(94, "Guinea-Bissau", "غينيا بيساو", "+245", 9, 9, "955012345", false, 94),   // GW
        new(95, "Guyana", "غيانا", "+592", 7, 7, "6091234", false, 95),   // GY
        new(96, "Haiti", "هايتي", "+509", 8, 8, "34101234", false, 96),   // HT
        new(97, "Honduras", "هندوراس", "+504", 8, 8, "91234567", false, 97),   // HN
        new(98, "Hong Kong SAR China", "هونغ كونغ الصينية (منطقة إدارية خاصة)", "+852", 8, 8, "51234567", false, 98),   // HK
        new(99, "Hungary", "هنغاريا", "+36", 9, 9, "201234567", false, 99),   // HU
        new(100, "Iceland", "آيسلندا", "+354", 7, 9, "6111234", false, 100),   // IS
        new(101, "India", "الهند", "+91", 10, 10, "8123456789", false, 101),   // IN
        new(102, "Indonesia", "إندونيسيا", "+62", 9, 12, "812345678", false, 102),   // ID
        new(103, "Iran", "إيران", "+98", 10, 10, "9123456789", false, 103),   // IR
        new(104, "Iraq", "العراق", "+964", 10, 10, "7912345678", false, 104),   // IQ
        new(105, "Ireland", "أيرلندا", "+353", 9, 9, "850123456", false, 105),   // IE
        new(106, "Isle of Man", "جزيرة مان", "+44", 10, 10, "7924123456", false, 106),   // IM
        new(107, "Israel", "إسرائيل", "+972", 9, 9, "502345678", false, 107),   // IL
        new(108, "Italy", "إيطاليا", "+39", 9, 10, "3123456789", false, 108),   // IT
        new(109, "Jamaica", "جامايكا", "+1", 10, 10, "8762101234", false, 109),   // JM
        new(110, "Japan", "اليابان", "+81", 10, 10, "9012345678", false, 110),   // JP
        new(111, "Jersey", "جيرسي", "+44", 10, 10, "7797712345", false, 111),   // JE
        new(112, "Jordan", "الأردن", "+962", 9, 9, "790123456", false, 112),   // JO
        new(113, "Kazakhstan", "كازاخستان", "+7", 10, 10, "7710009998", false, 113),   // KZ
        new(114, "Kenya", "كينيا", "+254", 9, 9, "712123456", false, 114),   // KE
        new(115, "Kiribati", "كيريباتي", "+686", 8, 8, "72001234", false, 115),   // KI
        new(116, "Kosovo", "كوسوفو", "+383", 8, 8, "43201234", false, 116),   // XK
        new(117, "Kuwait", "الكويت", "+965", 8, 8, "50012345", false, 117),   // KW
        new(118, "Kyrgyzstan", "قيرغيزستان", "+996", 9, 9, "700123456", false, 118),   // KG
        new(119, "Laos", "لاوس", "+856", 9, 10, "2023123456", false, 119),   // LA
        new(120, "Latvia", "لاتفيا", "+371", 8, 8, "21234567", false, 120),   // LV
        new(121, "Lebanon", "لبنان", "+961", 7, 8, "71123456", false, 121),   // LB
        new(122, "Lesotho", "ليسوتو", "+266", 8, 8, "50123456", false, 122),   // LS
        new(123, "Liberia", "ليبيريا", "+231", 7, 9, "770123456", false, 123),   // LR
        new(124, "Libya", "ليبيا", "+218", 9, 9, "912345678", false, 124),   // LY
        new(125, "Liechtenstein", "ليختنشتاين", "+423", 7, 9, "660234567", false, 125),   // LI
        new(126, "Lithuania", "ليتوانيا", "+370", 8, 8, "61234567", false, 126),   // LT
        new(127, "Luxembourg", "لوكسمبورغ", "+352", 9, 9, "628123456", false, 127),   // LU
        new(128, "Macao SAR China", "منطقة ماكاو الإدارية الخاصة", "+853", 8, 8, "66123456", false, 128),   // MO
        new(129, "Madagascar", "مدغشقر", "+261", 9, 9, "321234567", false, 129),   // MG
        new(130, "Malawi", "ملاوي", "+265", 9, 9, "991234567", false, 130),   // MW
        new(131, "Malaysia", "ماليزيا", "+60", 9, 10, "123456789", false, 131),   // MY
        new(132, "Maldives", "جزر المالديف", "+960", 7, 7, "7712345", false, 132),   // MV
        new(133, "Mali", "مالي", "+223", 8, 8, "65012345", false, 133),   // ML
        new(134, "Malta", "مالطا", "+356", 8, 8, "96961234", false, 134),   // MT
        new(135, "Marshall Islands", "جزر مارشال", "+692", 7, 7, "2351234", false, 135),   // MH
        new(136, "Martinique", "جزر المارتينيك", "+596", 9, 9, "696201234", false, 136),   // MQ
        new(137, "Mauritania", "موريتانيا", "+222", 8, 8, "22123456", false, 137),   // MR
        new(138, "Mauritius", "موريشيوس", "+230", 8, 8, "52512345", false, 138),   // MU
        new(139, "Mayotte", "مايوت", "+262", 9, 9, "639012345", false, 139),   // YT
        new(140, "Mexico", "المكسيك", "+52", 10, 10, "2221234567", false, 140),   // MX
        new(141, "Micronesia", "ميكرونيزيا", "+691", 7, 7, "3501234", false, 141),   // FM
        new(142, "Moldova", "مولدوفا", "+373", 8, 8, "62112345", false, 142),   // MD
        new(143, "Monaco", "موناكو", "+377", 8, 9, "612345678", false, 143),   // MC
        new(144, "Mongolia", "منغوليا", "+976", 8, 8, "88123456", false, 144),   // MN
        new(145, "Montenegro", "الجبل الأسود", "+382", 8, 8, "60123456", false, 145),   // ME
        new(146, "Montserrat", "مونتسرات", "+1", 10, 10, "6644923456", false, 146),   // MS
        new(147, "Morocco", "المغرب", "+212", 9, 9, "650123456", false, 147),   // MA
        new(148, "Mozambique", "موزمبيق", "+258", 9, 9, "821234567", false, 148),   // MZ
        new(149, "Myanmar (Burma)", "ميانمار (بورما)", "+95", 7, 10, "92123456", false, 149),   // MM
        new(150, "Namibia", "ناميبيا", "+264", 9, 9, "811234567", false, 150),   // NA
        new(151, "Nauru", "ناورو", "+674", 7, 7, "5551234", false, 151),   // NR
        new(152, "Nepal", "نيبال", "+977", 10, 10, "9841234567", false, 152),   // NP
        new(153, "Netherlands", "هولندا", "+31", 9, 11, "612345678", false, 153),   // NL
        new(154, "New Caledonia", "كاليدونيا الجديدة", "+687", 6, 6, "751234", false, 154),   // NC
        new(155, "New Zealand", "نيوزيلندا", "+64", 8, 10, "211234567", false, 155),   // NZ
        new(156, "Nicaragua", "نيكاراغوا", "+505", 8, 8, "81234567", false, 156),   // NI
        new(157, "Niger", "النيجر", "+227", 8, 8, "93123456", false, 157),   // NE
        new(158, "Nigeria", "نيجيريا", "+234", 10, 10, "8021234567", false, 158),   // NG
        new(159, "Niue", "نيوي", "+683", 4, 7, "8884012", false, 159),   // NU
        new(160, "Norfolk Island", "جزيرة نورفولك", "+672", 6, 6, "381234", false, 160),   // NF
        new(161, "North Korea", "كوريا الشمالية", "+850", 10, 10, "1921234567", false, 161),   // KP
        new(162, "North Macedonia", "مقدونيا الشمالية", "+389", 8, 8, "72345678", false, 162),   // MK
        new(163, "Northern Mariana Islands", "جزر ماريانا الشمالية", "+1", 10, 10, "6702345678", false, 163),   // MP
        new(164, "Norway", "النرويج", "+47", 8, 8, "40612345", false, 164),   // NO
        new(165, "Oman", "عُمان", "+968", 8, 8, "92123456", false, 165),   // OM
        new(166, "Pakistan", "باكستان", "+92", 10, 10, "3012345678", false, 166),   // PK
        new(167, "Palau", "بالاو", "+680", 7, 7, "6201234", false, 167),   // PW
        new(168, "Palestinian Territories", "الأراضي الفلسطينية", "+970", 9, 9, "599123456", false, 168),   // PS
        new(169, "Panama", "بنما", "+507", 7, 8, "61234567", false, 169),   // PA
        new(170, "Papua New Guinea", "بابوا غينيا الجديدة", "+675", 8, 8, "70123456", false, 170),   // PG
        new(171, "Paraguay", "باراغواي", "+595", 9, 9, "961456789", false, 171),   // PY
        new(172, "Peru", "بيرو", "+51", 9, 9, "912345678", false, 172),   // PE
        new(173, "Philippines", "الفلبين", "+63", 10, 10, "9051234567", false, 173),   // PH
        new(174, "Poland", "بولندا", "+48", 9, 9, "512345678", false, 174),   // PL
        new(175, "Portugal", "البرتغال", "+351", 9, 9, "912345678", false, 175),   // PT
        new(176, "Puerto Rico", "بورتوريكو", "+1", 10, 10, "7872345678", false, 176),   // PR
        new(177, "Qatar", "قطر", "+974", 8, 8, "33123456", false, 177),   // QA
        new(178, "Romania", "رومانيا", "+40", 9, 9, "712034567", false, 178),   // RO
        new(179, "Russia", "روسيا", "+7", 10, 10, "9123456789", false, 179),   // RU
        new(180, "Rwanda", "رواندا", "+250", 9, 9, "720123456", false, 180),   // RW
        new(181, "Réunion", "روينيون", "+262", 9, 9, "692123456", false, 181),   // RE
        new(182, "Samoa", "ساموا", "+685", 7, 10, "7212345", false, 182),   // WS
        new(183, "San Marino", "سان مارينو", "+378", 8, 8, "66661212", false, 183),   // SM
        new(184, "Senegal", "السنغال", "+221", 9, 9, "701234567", false, 184),   // SN
        new(185, "Serbia", "صربيا", "+381", 8, 10, "601234567", false, 185),   // RS
        new(186, "Seychelles", "سيشل", "+248", 7, 7, "2510123", false, 186),   // SC
        new(187, "Sierra Leone", "سيراليون", "+232", 8, 8, "25123456", false, 187),   // SL
        new(188, "Singapore", "سنغافورة", "+65", 8, 8, "81234567", false, 188),   // SG
        new(189, "Sint Maarten", "سانت مارتن", "+1", 10, 10, "7215205678", false, 189),   // SX
        new(190, "Slovakia", "سلوفاكيا", "+421", 9, 9, "912123456", false, 190),   // SK
        new(191, "Slovenia", "سلوفينيا", "+386", 8, 8, "31234567", false, 191),   // SI
        new(192, "Solomon Islands", "جزر سليمان", "+677", 5, 7, "7421234", false, 192),   // SB
        new(193, "Somalia", "الصومال", "+252", 7, 9, "71123456", false, 193),   // SO
        new(194, "South Africa", "جنوب أفريقيا", "+27", 5, 9, "711234567", false, 194),   // ZA
        new(195, "South Korea", "كوريا الجنوبية", "+82", 9, 10, "1020000000", false, 195),   // KR
        new(196, "South Sudan", "جنوب السودان", "+211", 9, 9, "977123456", false, 196),   // SS
        new(197, "Spain", "إسبانيا", "+34", 9, 9, "612345678", false, 197),   // ES
        new(198, "Sri Lanka", "سريلانكا", "+94", 9, 9, "712345678", false, 198),   // LK
        new(199, "St. Barthélemy", "سان بارتليمي", "+590", 9, 9, "690001234", false, 199),   // BL
        new(200, "St. Helena, Ascension & Tristan da Cunha", "سانت هيلينا", "+290", 5, 5, "51234", false, 200),   // SH
        new(201, "St. Kitts & Nevis", "سانت كيتس ونيفيس", "+1", 10, 10, "8697652917", false, 201),   // KN
        new(202, "St. Lucia", "سانت لوسيا", "+1", 10, 10, "7582845678", false, 202),   // LC
        new(203, "St. Martin", "سان مارتن", "+590", 9, 9, "690001234", false, 203),   // MF
        new(204, "St. Pierre & Miquelon", "سان بيير ومكويلون", "+508", 6, 9, "551234", false, 204),   // PM
        new(205, "St. Vincent & Grenadines", "سانت فنسنت وجزر غرينادين", "+1", 10, 10, "7844301234", false, 205),   // VC
        new(206, "Sudan", "السودان", "+249", 9, 9, "911231234", false, 206),   // SD
        new(207, "Suriname", "سورينام", "+597", 7, 7, "7412345", false, 207),   // SR
        new(208, "Svalbard & Jan Mayen", "سفالبارد وجان ماين", "+47", 8, 8, "41234567", false, 208),   // SJ
        new(209, "Sweden", "السويد", "+46", 9, 9, "701234567", false, 209),   // SE
        new(210, "Switzerland", "سويسرا", "+41", 9, 9, "781234567", false, 210),   // CH
        new(211, "Syria", "سوريا", "+963", 9, 9, "944567890", false, 211),   // SY
        new(212, "São Tomé & Príncipe", "ساو تومي وبرينسيبي", "+239", 7, 7, "9812345", false, 212),   // ST
        new(213, "Taiwan", "تايوان", "+886", 9, 9, "912345678", false, 213),   // TW
        new(214, "Tajikistan", "طاجيكستان", "+992", 9, 9, "917123456", false, 214),   // TJ
        new(215, "Tanzania", "تنزانيا", "+255", 9, 9, "621234567", false, 215),   // TZ
        new(216, "Thailand", "تايلاند", "+66", 9, 9, "812345678", false, 216),   // TH
        new(217, "Timor-Leste", "تيمور - ليشتي", "+670", 8, 8, "77212345", false, 217),   // TL
        new(218, "Togo", "توغو", "+228", 8, 8, "90112345", false, 218),   // TG
        new(219, "Tokelau", "توكيلاو", "+690", 4, 7, "7290", false, 219),   // TK
        new(220, "Tonga", "تونغا", "+676", 7, 7, "7715123", false, 220),   // TO
        new(221, "Trinidad & Tobago", "ترينيداد وتوباغو", "+1", 10, 10, "8682911234", false, 221),   // TT
        new(222, "Tristan da Cunha", "تريستان دا كونا", "+290", 4, 4, "8999", false, 222),   // TA
        new(223, "Tunisia", "تونس", "+216", 8, 8, "20123456", false, 223),   // TN
        new(224, "Turkmenistan", "تركمانستان", "+993", 8, 8, "66123456", false, 224),   // TM
        new(225, "Turks & Caicos Islands", "جزر توركس وكايكوس", "+1", 10, 10, "6492311234", false, 225),   // TC
        new(226, "Tuvalu", "توفالو", "+688", 6, 7, "901234", false, 226),   // TV
        new(227, "Türkiye", "تركيا", "+90", 10, 10, "5012345678", false, 227),   // TR
        new(228, "U.S. Virgin Islands", "جزر فيرجن الأمريكية", "+1", 10, 10, "3406421234", false, 228),   // VI
        new(229, "Uganda", "أوغندا", "+256", 9, 9, "712345678", false, 229),   // UG
        new(230, "Ukraine", "أوكرانيا", "+380", 9, 9, "501234567", false, 230),   // UA
        new(231, "United Arab Emirates", "الإمارات العربية المتحدة", "+971", 9, 9, "501234567", false, 231),   // AE
        new(232, "United Kingdom", "المملكة المتحدة", "+44", 10, 10, "7400123456", false, 232),   // GB
        new(233, "United States", "الولايات المتحدة", "+1", 10, 10, "2015550123", false, 233),   // US
        new(234, "Uruguay", "أورغواي", "+598", 8, 8, "94231234", false, 234),   // UY
        new(235, "Uzbekistan", "أوزبكستان", "+998", 9, 9, "912345678", false, 235),   // UZ
        new(236, "Vanuatu", "فانواتو", "+678", 7, 7, "5912345", false, 236),   // VU
        new(237, "Vatican City", "الفاتيكان", "+39", 9, 10, "3123456789", false, 237),   // VA
        new(238, "Venezuela", "فنزويلا", "+58", 10, 10, "4121234567", false, 238),   // VE
        new(239, "Vietnam", "فيتنام", "+84", 9, 9, "912345678", false, 239),   // VN
        new(240, "Wallis & Futuna", "جزر والس وفوتونا", "+681", 6, 6, "821234", false, 240),   // WF
        new(241, "Western Sahara", "الصحراء الغربية", "+212", 9, 9, "650123456", false, 241),   // EH
        new(242, "Yemen", "اليمن", "+967", 9, 9, "712345678", false, 242),   // YE
        new(243, "Zambia", "زامبيا", "+260", 9, 9, "955123456", false, 243),   // ZM
        new(244, "Zimbabwe", "زيمبابوي", "+263", 9, 9, "712345678", false, 244),   // ZW
        new(245, "Åland Islands", "جزر آلاند", "+358", 6, 10, "412345678", false, 245),   // AX
    ];
}
