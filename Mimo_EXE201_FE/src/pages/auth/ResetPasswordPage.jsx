import React, { useEffect, useState } from 'react';
import { Link, useNavigate, useSearchParams } from 'react-router-dom';
import { authService } from '../../services/modules/authService';
import { getApiErrorMessage, isConnectionError } from '../../services/api/mockConfig';
import './AuthPages.css';

const alertStyle = (ok) => ({
  padding: '12px 14px',
  background: ok ? '#f0fdf4' : '#fef2f2',
  border: `1px solid ${ok ? '#bbf7d0' : '#fecaca'}`,
  borderRadius: '12px',
  color: ok ? '#15803d' : '#b91c1c',
  fontSize: '13px',
  marginBottom: '16px',
});

/** Trang đặt mật khẩu mới, mở từ liên kết trong email: /reset-password?token=... */
export default function ResetPasswordPage() {
  const [searchParams] = useSearchParams();
  const navigate = useNavigate();
  // Đọc mã một lần rồi xóa khỏi thanh địa chỉ để không lưu lại trong lịch sử trình duyệt
  const [token] = useState(() => searchParams.get('token') || '');
  const [password, setPassword] = useState('');
  const [confirm, setConfirm] = useState('');
  const [error, setError] = useState('');
  const [done, setDone] = useState('');
  const [loading, setLoading] = useState(false);

  useEffect(() => {
    if (searchParams.get('token')) {
      navigate('/reset-password', { replace: true });
    }
  }, [searchParams, navigate]);

  const handleSubmit = async (e) => {
    e.preventDefault();
    setError('');
    if (password.length < 6) {
      setError('Mật khẩu phải có ít nhất 6 ký tự.');
      return;
    }
    if (password !== confirm) {
      setError('Mật khẩu xác nhận không trùng khớp.');
      return;
    }

    setLoading(true);
    try {
      const res = await authService.resetPassword(token, password);
      // Đăng xuất phiên cũ đang lưu trên trình duyệt này
      authService.logout();
      setDone(res?.data?.message || 'Đặt lại mật khẩu thành công. Vui lòng đăng nhập lại.');
    } catch (err) {
      setError(
        isConnectionError(err)
          ? 'Máy chủ đang khởi động hoặc mất kết nối. Vui lòng thử lại sau vài giây!'
          : getApiErrorMessage(err, 'Không thể đặt lại mật khẩu.')
      );
    } finally {
      setLoading(false);
    }
  };

  return (
    <div className="auth-page-wrapper">
      <div className="auth-bg-blob auth-bg-blob-1" />
      <div className="auth-bg-blob auth-bg-blob-2" />

      <header className="auth-navbar">
        <Link to="/" className="auth-logo-link">
          <img src="/images/logo.png" alt="Mimo Logo" className="auth-logo-img" />
        </Link>
        <div className="auth-nav-switch">
          Nhớ mật khẩu rồi? <Link to="/login">Đăng nhập</Link>
        </div>
      </header>

      <div className="auth-container" style={{ justifyContent: 'center' }}>
        <div className="auth-right">
          <div className="auth-card">
            <h2 className="auth-card-title">Đặt mật khẩu mới</h2>
            <p className="auth-card-subtitle">Chọn mật khẩu mới cho tài khoản Mimo của bạn.</p>

            {error && <div style={alertStyle(false)}>{error}</div>}
            {done && <div style={alertStyle(true)}>{done}</div>}

            {!token && !done && (
              <div style={alertStyle(false)}>
                Liên kết không hợp lệ. Hãy mở lại liên kết trong email hoặc yêu cầu liên kết mới.
              </div>
            )}

            {token && !done && (
              <form onSubmit={handleSubmit} className="auth-form">
                {[
                  { value: password, set: setPassword, label: 'Mật khẩu mới' },
                  { value: confirm, set: setConfirm, label: 'Nhập lại mật khẩu mới' },
                ].map((field) => (
                  <div className="auth-field-group" key={field.label}>
                    <label>{field.label}</label>
                    <div className="auth-input-container">
                      <span className="auth-input-icon">🔒</span>
                      <input
                        type="password"
                        className="auth-input"
                        placeholder={field.label}
                        autoComplete="new-password"
                        value={field.value}
                        onChange={(e) => field.set(e.target.value)}
                        required
                      />
                    </div>
                  </div>
                ))}
                <button type="submit" className="auth-submit-btn" disabled={loading}>
                  {loading ? 'Đang cập nhật...' : 'Đổi mật khẩu →'}
                </button>
              </form>
            )}

            <div style={{ textAlign: 'center', marginTop: '16px', display: 'flex', gap: '18px', justifyContent: 'center' }}>
              <Link to="/login" style={{ color: 'var(--mimo-blue)', fontWeight: 700, fontSize: '14px', textDecoration: 'none' }}>
                Về trang đăng nhập
              </Link>
              {!done && (
                <Link to="/forgot-password" style={{ color: 'var(--mimo-blue)', fontWeight: 700, fontSize: '14px', textDecoration: 'none' }}>
                  Gửi lại liên kết
                </Link>
              )}
            </div>
          </div>
        </div>
      </div>
    </div>
  );
}
