import React, { useCallback, useEffect, useState } from 'react';
import { adminService } from '../../services/modules/adminService';
import { getApiErrorMessage } from '../../services/api/mockConfig';

const card = {
  background: '#FFFFFF',
  border: '1px solid #E2E8F0',
  borderRadius: '18px',
  padding: '18px 20px',
  boxShadow: '0 1px 2px rgba(15, 23, 42, 0.04)',
};

const REASON_LABELS = {
  manual: 'Bấm đăng xuất',
  session_expired: 'Hết phiên đăng nhập',
};

const ROLE_LABELS = {
  student: 'Học viên',
  learner: 'Học viên',
  educator: 'Giáo viên',
  organization: 'Trường / tổ chức',
  curator: 'Chuyên gia nội dung',
  admin: 'Quản trị viên',
};

const PLAN_LABELS = { free: 'Mimo Free', pro: 'Mimo Pro' };

const fmt = (n) => Number(n || 0).toLocaleString('vi-VN');
const shortDate = (iso) => `${iso.slice(8, 10)}/${iso.slice(5, 7)}`;

function Kpi({ icon, label, value, hint, color = '#0F172A' }) {
  return (
    <div style={{ ...card, flex: '1 1 160px', minWidth: '150px' }}>
      <div style={{ fontSize: '22px' }}>{icon}</div>
      <div style={{ fontSize: '26px', fontWeight: 900, color, marginTop: '4px' }}>{value}</div>
      <div style={{ fontSize: '12.5px', fontWeight: 700, color: '#64748B' }}>{label}</div>
      {hint && <div style={{ fontSize: '11.5px', color: '#94A3B8', marginTop: '2px' }}>{hint}</div>}
    </div>
  );
}

function BarChart({ data, series, height = 130 }) {
  const max = Math.max(1, ...data.flatMap((d) => series.map((s) => d[s.key] || 0)));
  return (
    <div>
      <div style={{ display: 'flex', alignItems: 'flex-end', gap: data.length > 20 ? '2px' : '6px', height: `${height}px` }}>
        {data.map((d) => (
          <div
            key={d.date}
            style={{ flex: 1, display: 'flex', alignItems: 'flex-end', justifyContent: 'center', gap: '2px', height: '100%' }}
            title={`${shortDate(d.date)}: ${series.map((s) => `${s.label} ${fmt(d[s.key])}`).join(', ')}`}
          >
            {series.map((s) => (
              <div
                key={s.key}
                style={{
                  flex: 1,
                  maxWidth: '18px',
                  height: `${Math.max(d[s.key] > 0 ? 4 : 1, Math.round(((d[s.key] || 0) / max) * (height - 8)))}px`,
                  background: d[s.key] > 0 ? s.color : '#E2E8F0',
                  borderRadius: '4px 4px 0 0',
                }}
              />
            ))}
          </div>
        ))}
      </div>
      <div style={{ display: 'flex', gap: data.length > 20 ? '2px' : '6px', marginTop: '4px' }}>
        {data.map((d, i) => (
          <div key={d.date} style={{ flex: 1, textAlign: 'center', fontSize: '10px', color: '#94A3B8', overflow: 'hidden' }}>
            {data.length <= 10 || i % Math.ceil(data.length / 10) === 0 ? shortDate(d.date) : ''}
          </div>
        ))}
      </div>
      <div style={{ display: 'flex', gap: '14px', marginTop: '8px', flexWrap: 'wrap' }}>
        {series.map((s) => (
          <span key={s.key} style={{ fontSize: '12px', color: '#475569', fontWeight: 700 }}>
            <span style={{ display: 'inline-block', width: '10px', height: '10px', borderRadius: '3px', background: s.color, marginRight: '5px' }} />
            {s.label}
          </span>
        ))}
      </div>
    </div>
  );
}

function Breakdown({ title, items, labels = {}, emptyText }) {
  const total = items.reduce((sum, i) => sum + i.value, 0) || 1;
  return (
    <div style={{ ...card, flex: '1 1 240px' }}>
      <div style={{ fontSize: '14px', fontWeight: 800, color: '#0F172A', marginBottom: '10px' }}>{title}</div>
      {items.length === 0 ? (
        <div style={{ fontSize: '12.5px', color: '#94A3B8' }}>{emptyText}</div>
      ) : (
        items.map((i) => (
          <div key={i.label} style={{ marginBottom: '9px' }}>
            <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: '12.5px', color: '#475569', fontWeight: 700 }}>
              <span>{labels[i.label.toLowerCase()] || i.label}</span>
              <span>
                {fmt(i.value)} ({Math.round((i.value / total) * 100)}%)
              </span>
            </div>
            <div style={{ height: '7px', borderRadius: '999px', background: '#E2E8F0', overflow: 'hidden' }}>
              <div style={{ width: `${(i.value / total) * 100}%`, height: '100%', background: '#0284C7' }} />
            </div>
          </div>
        ))
      )}
    </div>
  );
}

/** Thống kê truy cập từ Google Analytics 4 (số liệu tổng hợp, chỉ Admin). */
export default function AdminTrafficPage() {
  const [days, setDays] = useState(7);
  const [data, setData] = useState(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  const load = useCallback(async (range) => {
    setLoading(true);
    setError('');
    try {
      const res = await adminService.getTrafficOverview(range);
      setData(res?.data || res);
    } catch (err) {
      setData(null);
      setError(getApiErrorMessage(err, 'Không tải được số liệu truy cập.'));
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    load(days);
  }, [days, load]);

  const s = data?.summary;

  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: '18px', paddingBottom: '40px' }}>
      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'flex-start', gap: '12px', flexWrap: 'wrap' }}>
        <div>
          <div style={{ fontSize: '12.5px', fontWeight: 800, color: '#0284C7' }}>Google Analytics 4</div>
          <h1 style={{ fontSize: '26px', fontWeight: 900, color: '#0F172A', margin: '2px 0 0 0' }}>📈 Thống Kê Truy Cập</h1>
          <p style={{ color: '#64748B', fontSize: '14px', margin: '4px 0 0 0' }}>
            Lượt đăng nhập, đăng xuất, người dùng hoạt động và trang được xem nhiều nhất.
          </p>
        </div>
        <div style={{ display: 'flex', gap: '8px', alignItems: 'center' }}>
          {[7, 30].map((d) => (
            <button
              key={d}
              onClick={() => setDays(d)}
              style={{
                padding: '9px 16px',
                borderRadius: '999px',
                border: `2px solid ${days === d ? '#0284C7' : '#E2E8F0'}`,
                background: days === d ? '#E0F2FE' : '#FFFFFF',
                color: days === d ? '#0369A1' : '#475569',
                fontWeight: 800,
                fontSize: '13px',
                cursor: 'pointer',
              }}
            >
              {d} ngày
            </button>
          ))}
          <button
            onClick={() => load(days)}
            disabled={loading}
            style={{ padding: '9px 14px', borderRadius: '999px', border: '1px solid #CBD5E1', background: '#FFFFFF', cursor: 'pointer', fontWeight: 700, fontSize: '13px' }}
          >
            🔄 Làm mới
          </button>
        </div>
      </div>

      <div style={{ background: '#FFFBEB', border: '1px solid #FDE68A', borderRadius: '14px', padding: '10px 14px', fontSize: '12.5px', color: '#78350F' }}>
        ℹ️ Số liệu chỉ tính người dùng <strong>đã đồng ý cookie</strong> và không dùng trình chặn quảng cáo nên thấp hơn thực tế. Báo cáo
        có thể trễ vài giờ; riêng “Đang online” gần thời gian thực. Dữ liệu là tổng hợp, không có tên hay email người dùng.
      </div>

      {loading && <div style={{ ...card, color: '#64748B' }}>⏳ Đang lấy số liệu từ Google Analytics...</div>}

      {error && !loading && (
        <div style={{ ...card, borderColor: '#FECACA', background: '#FEF2F2', color: '#B91C1C', fontSize: '14px' }}>⚠️ {error}</div>
      )}

      {data && !data.configured && !loading && (
        <div style={{ ...card, borderColor: '#FDE68A', background: '#FFFBEB' }}>
          <div style={{ fontWeight: 900, color: '#92400E', fontSize: '16px', marginBottom: '6px' }}>Chưa kết nối Google Analytics</div>
          <div style={{ color: '#78350F', fontSize: '13.5px', lineHeight: 1.6 }}>
            {data.message}
            <br />
            Cần cấu hình 2 biến môi trường trên Render: <code>GoogleAnalytics__PropertyId</code> và <code>GoogleAnalytics__ServiceAccountJson</code>.
            Xem hướng dẫn trong tài liệu <code>HUONG_DAN_GA_ADMIN.md</code>.
          </div>
        </div>
      )}

      {data?.configured && s && !loading && (
        <>
          <div style={{ display: 'flex', gap: '12px', flexWrap: 'wrap' }}>
            <Kpi icon="🟢" label="Đang online" value={data.activeNow ?? '—'} hint="~30 phút gần nhất" color="#16A34A" />
            <Kpi icon="👥" label="Người dùng hoạt động" value={fmt(s.activeUsers)} hint={`${days} ngày`} />
            <Kpi icon="🆕" label="Người dùng mới" value={fmt(s.newUsers)} />
            <Kpi icon="🖥️" label="Phiên truy cập" value={fmt(s.sessions)} />
            <Kpi icon="📄" label="Lượt xem trang" value={fmt(s.pageViews)} />
          </div>
          <div style={{ display: 'flex', gap: '12px', flexWrap: 'wrap' }}>
            <Kpi icon="🔑" label="Lượt đăng nhập" value={fmt(s.logins)} color="#0284C7" />
            <Kpi icon="🚪" label="Lượt đăng xuất" value={fmt(s.logouts)} color="#D97706" />
            <Kpi icon="📝" label="Đăng ký mới" value={fmt(s.signUps)} />
            <Kpi icon="✅" label="Bài học hoàn thành" value={fmt(s.lessonsCompleted)} />
            <Kpi
              icon="👑"
              label="Thanh toán Pro"
              value={fmt(s.purchases)}
              hint={s.purchaseRevenue > 0 ? `${fmt(s.purchaseRevenue)} đ` : undefined}
              color="#B45309"
            />
          </div>

          <div style={{ display: 'flex', gap: '14px', flexWrap: 'wrap' }}>
            <div style={{ ...card, flex: '2 1 420px' }}>
              <div style={{ fontSize: '14px', fontWeight: 800, color: '#0F172A', marginBottom: '10px' }}>Đăng nhập và đăng xuất theo ngày</div>
              <BarChart
                data={data.daily}
                series={[
                  { key: 'logins', label: 'Đăng nhập', color: '#0284C7' },
                  { key: 'logouts', label: 'Đăng xuất', color: '#F59E0B' },
                ]}
              />
            </div>
            <div style={{ ...card, flex: '1 1 320px' }}>
              <div style={{ fontSize: '14px', fontWeight: 800, color: '#0F172A', marginBottom: '10px' }}>Người dùng hoạt động theo ngày</div>
              <BarChart data={data.daily} series={[{ key: 'activeUsers', label: 'Người dùng', color: '#16A34A' }]} />
            </div>
          </div>

          <div style={{ display: 'flex', gap: '14px', flexWrap: 'wrap' }}>
            <Breakdown title="Lý do đăng xuất" items={data.logoutReasons} labels={REASON_LABELS} emptyText="Chưa có dữ liệu." />
            <Breakdown title="Theo vai trò" items={data.byRole} labels={ROLE_LABELS} emptyText="Chưa có dữ liệu." />
            <Breakdown title="Theo gói" items={data.byPlan} labels={PLAN_LABELS} emptyText="Chưa có dữ liệu." />
          </div>

          {data.customDimensionsMissing && (
            <div style={{ ...card, background: '#F8FAFC', fontSize: '12.5px', color: '#475569', lineHeight: 1.6 }}>
              💡 Các biểu đồ “Lý do đăng xuất / vai trò / gói” cần đăng ký <strong>định nghĩa tùy chỉnh</strong> trong GA
              (<code>reason</code>, <code>role</code>, <code>plan</code>) và có thể mất khoảng 24 giờ để có dữ liệu.
            </div>
          )}

          <div style={card}>
            <div style={{ fontSize: '14px', fontWeight: 800, color: '#0F172A', marginBottom: '8px' }}>Trang được xem nhiều nhất</div>
            {data.topPages.length === 0 ? (
              <div style={{ fontSize: '12.5px', color: '#94A3B8' }}>Chưa có dữ liệu.</div>
            ) : (
              data.topPages.map((p) => (
                <div
                  key={p.path}
                  style={{ display: 'flex', justifyContent: 'space-between', padding: '7px 0', borderBottom: '1px solid #F1F5F9', fontSize: '13px' }}
                >
                  <code style={{ color: '#0F172A' }}>{p.path}</code>
                  <strong style={{ color: '#475569' }}>{fmt(p.views)}</strong>
                </div>
              ))
            )}
          </div>

          <div style={{ fontSize: '11.5px', color: '#94A3B8', textAlign: 'right' }}>
            Cập nhật lúc {new Date(data.generatedAt).toLocaleString('vi-VN')} (lưu tạm vài phút)
          </div>
        </>
      )}
    </div>
  );
}
