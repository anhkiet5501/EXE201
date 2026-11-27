import React, { useEffect, useRef, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { useAuth } from '../../contexts/AuthContext';
import { authService } from '../../services/modules/authService';
import { getRedirectPathByRole } from '../../utils/roleRedirect';
import { getApiErrorMessage, isConnectionError } from '../../services/api/mockConfig';

// Client ID là thông tin công khai (nằm trong mã nguồn trang web). Chưa cấu hình thì ẩn toàn bộ khu vực Google.
const CLIENT_ID = import.meta.env.VITE_GOOGLE_CLIENT_ID || '';
const SCRIPT_SRC = 'https://accounts.google.com/gsi/client';

let scriptPromise = null;

function loadGoogleScript() {
  if (window.google?.accounts?.id) return Promise.resolve();
  if (!scriptPromise) {
    scriptPromise = new Promise((resolve, reject) => {
      const script = document.createElement('script');
      script.src = SCRIPT_SRC;
      script.async = true;
      script.onload = resolve;
      script.onerror = () => {
        scriptPromise = null;
        script.remove();
        reject(new Error('Không tải được Google Sign-In'));
      };
      document.head.appendChild(script);
    });
  }
  return scriptPromise;
}

/** Nút "Đăng nhập bằng Google" chính thức (Google Identity Services). Backend xác thực ID token. */
export default function GoogleSignInSection({ dividerText = 'Hoặc đăng nhập bằng', buttonText = 'signin_with' }) {
  const { login } = useAuth();
  const navigate = useNavigate();
  const buttonRef = useRef(null);
  const [error, setError] = useState('');
  const [loading, setLoading] = useState(false);

  // Giữ callback mới nhất mà không phải khởi tạo lại nút Google
  const handlerRef = useRef(null);
  useEffect(() => {
    handlerRef.current = async ({ credential }) => {
      setError('');
      setLoading(true);
      try {
        const response = await authService.googleLogin(credential);
        const { user, token } = response.data;
        login(user, token, 'google');
        navigate(getRedirectPathByRole(user.role), { replace: true });
      } catch (err) {
        setError(
          isConnectionError(err)
            ? 'Máy chủ đang khởi động hoặc mất kết nối. Vui lòng thử lại sau vài giây!'
            : getApiErrorMessage(err, 'Đăng nhập bằng Google không thành công.')
        );
      } finally {
        setLoading(false);
      }
    };
  });

  useEffect(() => {
    if (!CLIENT_ID) return undefined;
    let cancelled = false;

    loadGoogleScript()
      .then(() => {
        if (cancelled || !buttonRef.current) return;
        window.google.accounts.id.initialize({
          client_id: CLIENT_ID,
          callback: (response) => handlerRef.current?.(response),
        });
        window.google.accounts.id.renderButton(buttonRef.current, {
          theme: 'outline',
          size: 'large',
          shape: 'pill',
          text: buttonText,
          locale: 'vi',
          width: Math.min(360, buttonRef.current.offsetWidth || 320),
        });
      })
      .catch(() => {
        if (!cancelled) setError('Không tải được nút đăng nhập Google. Hãy kiểm tra mạng hoặc trình chặn quảng cáo.');
      });

    return () => {
      cancelled = true;
    };
  }, [buttonText]);

  if (!CLIENT_ID) return null;

  return (
    <>
      <div className="auth-divider">
        <span>{dividerText}</span>
      </div>
      {error && (
        <div style={{ padding: '10px 12px', background: '#fef2f2', border: '1px solid #fecaca', borderRadius: '12px', color: '#b91c1c', fontSize: '13px', marginBottom: '10px' }}>
          {error}
        </div>
      )}
      <div ref={buttonRef} style={{ display: 'flex', justifyContent: 'center', width: '100%', minHeight: '44px', marginBottom: '12px' }} />
      {loading && <div style={{ textAlign: 'center', fontSize: '13px', color: '#64748B' }}>Đang đăng nhập bằng Google...</div>}
    </>
  );
}
