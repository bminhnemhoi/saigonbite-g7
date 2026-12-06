"""Scene list and narration of the Final demo video. Subtitles show the text as written; TTS reads it after SAY_MAP."""
K = "Lê Xuân Khánh · 524H0055"
M = "Ngô Bình Minh · 524H0169"
BOTH = "Cả nhóm"

SCENES = [
    dict(id="s01", kind="card", card="title", beats=[
        "Xin chào thầy Phạm Thái Kỳ Trung. Đây là video demo cuối kỳ của nhóm G7, môn Nhập môn Kỹ thuật phần mềm.",
        "Sản phẩm là SaigonBite, hệ thống bếp chỉ giao hàng tại Thành phố Hồ Chí Minh. Phiên bản trong video là v1.1.0.",
    ]),
    dict(id="s02", kind="card", card="scope", beats=[
        "Bài toán: một mạng lưới bếp chỉ giao hàng phục vụ hai loại khách, khách nội địa và khách du lịch nước ngoài. "
        "Giá thay đổi theo tải của từng bếp, giờ cao điểm và trời mưa.",
        "Nhóm làm ở Tier 4. Ngoài ASP.NET Core MVC, Entity Framework Core và SQL Server, sản phẩm có cổng thanh toán sandbox, "
        "bảng điều khiển quản trị tương tác và kiểm thử đầu cuối bằng Playwright.",
        "Mỗi thành viên sở hữu một use case có đủ thêm, xem, sửa, xóa. Khánh làm UC1, Đặt và quản lý đơn hàng. "
        "Minh làm UC2, Quản lý bếp và sức chứa.",
    ]),
    dict(id="s03", kind="still", title="Từ thiết kế Phần 2 đến sản phẩm", owner=BOTH, beats=[
        "Video đi theo đúng thiết kế ở Phần 2. Sơ đồ use case cho thấy ranh giới hệ thống, hai loại khách hàng, bếp, shipper và quản trị viên.",
        "Sơ đồ trạng thái quy định đơn hàng đi qua tám trạng thái. Mọi bước chuyển không hợp lệ đều bị chặn ở phía máy chủ.",
        "Thanh toán dùng mẫu Strategy: mỗi phương thức là một lớp riêng, bộ chọn nhận tất cả các lớp đã đăng ký.",
        "Còn đây là kiến trúc thực tế: ba dự án theo ba tầng, controller chỉ gọi dịch vụ nghiệp vụ qua interface. Bây giờ mời thầy xem sản phẩm đang chạy.",
    ]),
    dict(id="c1", kind="card", card="chapter", chapter=("Phần 1", "UC1 · Đặt và quản lý đơn hàng", K), beats=[
        "Phần một: UC1, Đặt và quản lý đơn hàng, do Khánh phụ trách.",
    ]),
    dict(id="s04", kind="app", title="UC1 · Khách nội địa đặt đơn", owner=K, beats=[
        "Trang dùng thử cho phép vào từng vai bằng tài khoản mẫu, không cần nhập mật khẩu. Đầu tiên là khách nội địa.",
        "Khách giao đến Landmark 81. Hub Thủ Đức đang tải 20 phần trăm nên được giảm 10 phần trăm tiền món. "
        "Hub Quận 1 đã đầy nên tạm ngưng nhận đơn, còn Hub Quận 7 nằm ngoài vùng giao 8 ki lô mét.",
        "Khách mở Hub Thủ Đức và chọn đúng ví dụ trong đề: hai phở bò tái, một gỏi cuốn tôm thịt và một bánh mì thịt nướng. Giỏ hàng bên phải cập nhật sau mỗi lần thêm món.",
        "Trang thanh toán tách giá theo quy tắc BR10. Tạm tính 200 nghìn, giảm bếp vắng 20 nghìn, phí giao 3,2 ki lô mét là 25 nghìn, "
        "không có phụ phí giờ cao điểm hay mưa. Tổng cộng 205 nghìn đồng, khớp với ví dụ của đề bài.",
        "Khách nội địa không chọn được Apple Pay và PayPal, theo quy tắc BR13. Khách chọn tiền mặt khi nhận hàng và đặt đơn.",
        "Đơn được tạo ở trạng thái Đã đặt. Giá được chốt cùng giờ đặt, tải bếp và thời tiết, nên đơn này luôn giữ đúng số tiền đã báo.",
    ]),
    dict(id="s05", kind="app", title="UC1 · Khách du lịch đặt đơn", owner=K, beats=[
        "Bây giờ đổi sang khách du lịch nước ngoài. Giao diện chuyển sang tiếng Anh bằng một nút.",
        "Khách du lịch cũng mở Hub Thủ Đức, lần này chọn hai poke cá hồi, một salad gà nướng và một nước cam. Tên món và giá hiển thị bằng tiếng Anh, giá vẫn tính bằng đồng.",
        "Mã WELCOME10 giảm thêm 10 phần trăm. Đơn từ 300 nghìn được miễn phí giao. Tổng cộng 259 nghìn đồng.",
        "Khách du lịch dùng Apple Pay hoặc PayPal, còn MoMo, VNPay và ZaloPay chỉ dành cho khách nội địa. "
        "PayPal ở đây là bản mô phỏng có ghi nhãn, vì nhóm không xin được khóa sandbox của PayPal.",
        "Khách duyệt thanh toán. Hệ thống lưu mã giao dịch vào đơn và đơn ở trạng thái Đã đặt.",
    ]),
    dict(id="s06", kind="app", title="UC1 · Sửa và hủy đơn", owner=K, beats=[
        "Quay lại khách nội địa. Khi đơn còn ở trạng thái Đã đặt, khách được sửa món. Khách tăng phở bò tái lên ba tô.",
        "Giá mới được tính lại theo điều kiện đã lưu lúc đặt: vẫn tải bếp 20 phần trăm và cùng giờ đặt, không lấy tải của bếp ở thời điểm sửa.",
        "Khách lưu thay đổi. Đơn hiện tổng mới.",
        "Tiếp theo là hủy đơn. Khách đặt một đơn khác và trả bằng VNPay mô phỏng. Thanh toán ở trạng thái Đã thanh toán.",
        "Khách hủy khi đơn còn Đã đặt. Theo quy tắc BR16, tiền được hoàn và thanh toán chuyển sang Đã hoàn tiền.",
    ]),
    dict(id="s07", kind="app", title="UC1 · Vòng đời đơn qua các vai", owner=K, beats=[
        "Giờ theo đơn đầu tiên qua các vai. Nút bước tiếp theo đưa thẳng sang bảng đơn của bếp.",
        "Bếp nhận đơn, bắt đầu nấu, rồi báo sẵn sàng. Mỗi bước là một lần chuyển trạng thái được máy chủ kiểm tra.",
        "Quản trị viên phân công shipper cho đơn đã sẵn sàng.",
        "Shipper nhận món. Với đơn tiền mặt, nút Đã giao bị khóa cho đến khi shipper xác nhận đã thu tiền, theo quy tắc BR14.",
        "Quay về khách: đơn đã giao, và lịch sử trạng thái ghi lại từng bước.",
        "Cuối cùng là một chuyển trạng thái không hợp lệ. Khách đang mở một đơn Đã đặt, trong khi bếp ở máy khác đã bắt đầu nấu.",
        "Khách bấm Hủy trên trang cũ. Máy chủ từ chối vì đơn đã sang Đang nấu, theo quy tắc BR15. Giao diện không phải là lớp bảo vệ duy nhất.",
    ]),
    dict(id="c2", kind="card", card="chapter", chapter=("Phần 2", "UC2 · Quản lý bếp và sức chứa", M), beats=[
        "Phần hai: UC2, Quản lý bếp và sức chứa, do Minh phụ trách.",
    ]),
    dict(id="s08", kind="app", title="UC2 · Bếp và sức chứa", owner=M, beats=[
        "Quản trị viên mở trang Bếp và sức chứa. Tải được chia ba mức: dưới 30 phần trăm là bếp vắng và được giảm 10 phần trăm, "
        "từ 90 phần trăm trở lên là đầy và ngưng nhận đơn.",
        "Thêm một bếp mới ở Nhà Bè. Nếu sức chứa bằng 0, hệ thống báo lỗi ngay.",
        "Nhập sức chứa 12 và lưu. Bếp mới có tải 0 phần trăm.",
        "Sửa sức chứa lên 15. Sức chứa mới được dùng ngay cho lượt giảm giá và chặn đơn tiếp theo.",
        "Xóa bếp là xóa mềm: bếp mới được tắt và vẫn nằm trong danh sách với trạng thái Ngưng.",
        "Còn Hub Quận 1 vẫn có đơn đang chạy, nên hệ thống từ chối tắt bếp này. Lịch sử đơn và báo cáo không bị mất.",
    ]),
    dict(id="s09", kind="app", title="Tier 4 (b) · Bảng điều khiển và cờ mưa", owner=M, beats=[
        "Trang tổng quan là bảng điều khiển Tier 4 của Minh. Thẻ số liệu, doanh thu 14 ngày, tải bếp trực tiếp và cơ cấu thanh toán "
        "lấy từ cùng dịch vụ với báo cáo R1 và R2.",
        "Bảng lọc được theo khoảng ngày và theo bếp.",
        "Cờ mưa lớn cũng nằm ở đây. Khi bật, đơn mới được cộng 10 nghìn đồng, còn đơn đã đặt giữ nguyên giá đã chốt.",
        "Thử ngay với khách nội địa: giỏ hàng mới ở Hub Thủ Đức có thêm dòng phụ phí mưa lớn 10 nghìn đồng.",
    ]),
    dict(id="s10", kind="app", title="Báo cáo R1 và R2", owner=f"R1: {K}  ·  R2: {M}", beats=[
        "Báo cáo R1 Doanh thu do Khánh làm. Doanh thu được chia theo danh mục thương hiệu và theo phương thức thanh toán. "
        "Đơn bị hủy và đơn giao thất bại không được tính.",
        "Tổng các dòng phương thức bằng đúng tổng doanh thu. Kiểm thử E2E-06 so con số này với bảng điều khiển.",
        "Báo cáo R2 Hiệu suất bếp do Minh làm: số đơn đã xử lý, thời gian chuẩn bị trung bình, tải hiện tại và số đơn được giảm bếp vắng. "
        "Hub Gò Vấp đã ngưng nhưng vẫn còn trong báo cáo.",
    ]),
    dict(id="c3", kind="card", card="chapter", chapter=("Phần 3", "Tier 4, Change Request và kiểm thử", BOTH), beats=[
        "Phần ba: cổng thanh toán thật, Change Request và kết quả kiểm thử.",
    ]),
    dict(id="s11", kind="still", title="Tier 4 (a) · VNPay Sandbox", owner=K, beats=[
        "Cổng thanh toán thật của Tier 4 là VNPay Sandbox, do Khánh tích hợp. Ngày 29 tháng 11, trên bản chạy đầu tiên ở Somee, "
        "đơn SB-26-01194 trị giá 205 nghìn đồng được trả trên trang thử của VNPay.",
        "Máy chủ chỉ ghi nhận Đã thanh toán sau khi kiểm tra chữ ký trong thông báo IPN của VNPay, kèm mã giao dịch 15752947.",
        "Khi khách hủy, yêu cầu hoàn tiền đã được gửi nhưng VNPay không xác nhận, nên đơn hiện Chờ hoàn tiền thay vì báo hoàn xong. "
        "Bản trên Azure dùng VNPay mô phỏng có ghi nhãn.",
    ]),
    dict(id="s12", kind="still", title="Change Request · ZaloPay", owner=K, beats=[
        "Change Request tuần 5 yêu cầu thêm ví ZaloPay. Nhờ mẫu Strategy, thay đổi chỉ là một lớp mới và một dòng đăng ký.",
        "Commit ab3b4e3 sửa 7 tệp, trong đó có một tệp kiểm thử mới. Các lớp MoMo, VNPay, tiền mặt, Apple Pay, PayPal và bộ chọn không bị sửa.",
    ]),
    dict(id="s13", kind="still", title="Kiểm thử và CI", owner=BOTH, beats=[
        "Kiểm thử được chạy lại trên commit của bản v1.1.0: 160 trên 160 kiểm thử đơn vị đạt, gồm các ca phân vùng tương đương, "
        "giá trị biên và 15 chuyển trạng thái không hợp lệ.",
        "11 trên 11 kiểm thử đầu cuối Playwright đạt. Khánh viết các luồng đặt đơn, Minh làm khung Playwright và các bài kiểm tra quản trị.",
        "GitHub Actions chạy toàn bộ bộ kiểm thử mỗi lần đẩy lên nhánh main.",
    ]),
    dict(id="s14", kind="still", title="Triển khai · saigonbite-g7.azurewebsites.net/demo", owner="Azure App Service + Azure SQL", beats=[
        "Bản v1.1.0 đang chạy trên Azure App Service với Azure SQL. Thầy có thể mở trang dùng thử ở địa chỉ trên màn hình.",
    ]),
    dict(id="s15", kind="card", card="end", beats=[
        "Mã nguồn, các bản phát hành và hướng dẫn chạy nằm trên GitHub. Nhóm G7 cảm ơn thầy đã xem.",
    ]),
]

SAY_MAP = [
    ("ASP.NET Core MVC", "A S P chấm NET Core M V C"), ("SQL Server", "SQL Server"), ("Azure SQL", "Azure SQL"),
    ("v1.1.0", "1 chấm 1 chấm 0"), ("UC1", "U C 1"), ("UC2", "U C 2"), ("E2E-06", "E 2 E 06"),
    ("BR10", "B R 10"), ("BR13", "B R 13"), ("BR14", "B R 14"), ("BR15", "B R 15"), ("BR16", "B R 16"),
    ("R1", "R 1"), ("R2", "R 2"), ("IPN", "I P N"), ("SB-26-01194", "S B 26, 0 1 1 9 4"),
    ("15752947", "1 5 7 5 2 9 4 7"), ("ab3b4e3", "a b 3 b 4 e 3"), ("WELCOME10", "Welcome 10"),
    ("Tier 4 (b)", "Tier 4 b"), ("Tier 4 (a)", "Tier 4 a"), ("3,2 ki lô mét", "3 phẩy 2 ki lô mét"),
]


def say(text):
    for a, b in SAY_MAP:
        text = text.replace(a, b)
    return text
