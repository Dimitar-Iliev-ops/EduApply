import { Bar, BarChart, CartesianGrid, ResponsiveContainer, Tooltip, XAxis, YAxis } from 'recharts'

export default function MetricChart({ data, label }: { data: { name: string; count: number }[]; label: string }) {
  return <div className="admin-chart" role="img" aria-label={data.map(item => item.name + ': ' + item.count).join(', ')}>
    <ResponsiveContainer width="100%" height={220} minWidth={0}>
      <BarChart data={data} margin={{ left: -16, right: 12 }}>
        <CartesianGrid strokeDasharray="3 3" vertical={false} />
        <XAxis dataKey="name" minTickGap={12} />
        <YAxis allowDecimals={false} />
        <Tooltip />
        <Bar name={label} dataKey="count" fill="#22755f" radius={[4, 4, 0, 0]} isAnimationActive={false} />
      </BarChart>
    </ResponsiveContainer>
  </div>
}
