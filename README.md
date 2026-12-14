# SalesClient – BTH6 SOA

# 1. Giới thiệu
SalesClient là ứng dụng kết nối quy trình bán hàng và giao diện client cho hệ thống bán hàng trong bài thực hành số 6 môn Service-Oriented Architecture (SOA). Ứng dụng tích hợp trực tiếp với các dịch vụ đã xây dựng ở các bài thực hành trước gồm Auth (BTH2), ProductService (BTH3), OrderService (BTH4) và ReportService (BTH5).

# 2. Công nghệ sử dụng
- C# và ASP.NET Core Web API (.NET 8)
- HttpClientFactory (kết nối các dịch vụ SOA)
- HTML, CSS, JavaScript (giao diện client)
- Swagger / OpenAPI
- Postman Collection

# 3. Chức năng
- Đăng nhập lấy JWT qua dịch vụ xác thực (BTH2).
- Xem danh sách và thêm sản phẩm từ ProductService.
- Chọn sản phẩm vào giỏ hàng và tạo đơn hàng qua OrderService (tự động thêm 'order_items' và cập nhật tồn kho sản phẩm).
- Cập nhật trạng thái đơn hàng sang 'completed' và tự động tạo báo cáo đơn hàng, báo cáo sản phẩm qua ReportService.
- Xem thống kê tổng hợp và chi tiết báo cáo đơn hàng, báo cáo sản phẩm.

# 4. Các API quy trình

| Method | Endpoint | Chức năng |
|---|---|---|
| POST | '/api/auth/login' | Đăng nhập lấy JWT từ BTH2 |
| GET | '/api/products' | Lấy danh sách sản phẩm từ ProductService |
| POST | '/api/products' | Thêm sản phẩm mới vào ProductService |
| POST | '/api/checkout' | Quy trình đặt hàng (tạo đơn, thêm chi tiết, cập nhật tồn kho) |
| GET | '/api/orders' | Lấy danh sách đơn hàng từ OrderService |
| PUT | '/api/orders/{id}/complete' | Hoàn thành đơn hàng và tạo báo cáo đơn hàng, sản phẩm |
| GET | '/api/reports/orders' | Thống kê danh sách báo cáo đơn hàng |
| GET | '/api/reports/orders/{id}' | Xem chi tiết báo cáo một đơn hàng |
| GET | '/api/reports/products' | Thống kê danh sách báo cáo sản phẩm |
| GET | '/api/reports/products/{id}' | Xem chi tiết báo cáo một sản phẩm |

# 5. Cách chạy
1. Khởi chạy đồng thời 4 dịch vụ trước đó theo profile HTTP:
   - AuthService (BTH2): 'http://localhost:5144'
   - ProductService (BTH3): 'http://localhost:5145'
   - OrderService (BTH4): 'http://localhost:5146'
   - ReportService (BTH5): 'http://localhost:5147'
2. Mở project 'SalesClient.csproj' bằng Visual Studio và chạy bằng profile HTTP.
3. Truy cập giao diện web tại 'http://localhost:5148' hoặc Swagger tại 'http://localhost:5148/swagger'.
4. Có thể import file 'SalesWorkflow.postman_collection.json' vào Postman để kiểm thử từng bước của quy trình.

# 6. Kết nối dịch vụ
Các địa chỉ dịch vụ được cấu hình trong 'appsettings.json' tại mục 'ServiceUrls'.
