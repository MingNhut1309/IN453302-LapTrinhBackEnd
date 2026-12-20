-- Các câu truy vấn kiểm tra dữ liệu

-- (a) Danh sách họ tên thành viên và tên khoá học đã được xác nhận, sắp xếp theo họ tên
SELECT m.full_name, c.title
FROM registrations r
JOIN members m ON m.id = r.member_id
JOIN courses c ON c.id = r.course_id
WHERE r.status = 'confirmed'
ORDER BY m.full_name;

-- (b) Thống kê số lượt đăng ký theo từng khoá học (kể cả khoá chưa có người đăng ký)
-- Dùng LEFT JOIN để giữ lại cả các khoá học chưa có bản ghi nào bên bảng registrations (INNER JOIN sẽ làm mất các khoá này); kết hợp COUNT(r.id) để bỏ qua giá trị NULL và trả về 0.
SELECT c.title, COUNT(r.id) AS so_dang_ky
FROM courses c
LEFT JOIN registrations r ON r.course_id = c.id
GROUP BY c.id, c.title
ORDER BY c.id;

-- (c) Thành viên chưa đăng ký bất kỳ khoá học nào
SELECT m.id, m.full_name
FROM members m
WHERE NOT EXISTS (
  SELECT 1
  FROM registrations r
  WHERE r.member_id = m.id
);
