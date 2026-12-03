interface Series {
  label: string;
  color: string;
  data: readonly (number | null)[];
}

interface Props {
  title: string;
  xLabel: string;
  xMax: number;
  xStep: number;
  labels: readonly string[];
  series: readonly Series[];
  unit?: string;
}

const width = 880;
const left = 190;
const right = 24;
const top = 24;
const rowHeight = 62;

const numberFormat = new Intl.NumberFormat("fr-FR", { maximumFractionDigits: 2 });
const formatValue = (value: number) => numberFormat.format(value);

export default function RunsChart({ title, xLabel, xMax, xStep, labels, series, unit = "" }: Props) {
  const plotWidth = width - left - right;
  const axisY = top + series.length * rowHeight;
  const height = axisY + 28;
  const ticks = Array.from({ length: Math.floor(xMax / xStep) + 1 }, (_, index) => index * xStep);

  const rows = series.map((item, seriesIndex) => {
    const points = item.data
      .map((value, index) => (value == null ? null : { value, label: labels[index] ?? `Run ${index + 1}` }))
      .filter((point): point is { value: number; label: string } => point !== null)
      .sort((a, b) => a.value - b.value);
    const mean = points.length > 0 ? points.reduce((sum, point) => sum + point.value, 0) / points.length : null;

    return { ...item, points, mean, y: top + seriesIndex * rowHeight + rowHeight / 2 };
  });

  return (
    <figure style={{ margin: "1.5rem 0 0.5rem" }}>
      <figcaption style={{ fontSize: "1.1rem", fontWeight: 600, marginBottom: "0.5rem" }}>{title}</figcaption>
      <svg
        viewBox={`0 0 ${width} ${height}`}
        role="img"
        aria-label={`${title} ; comparaison de ${series.map((item) => item.label).join(" et ")}`}
        style={{ width: "100%", height: "auto", display: "block", overflow: "visible" }}
      >
        {ticks.map((tick) => {
          const x = left + (tick / xMax) * plotWidth;
          return (
            <g key={tick}>
              <line x1={x} y1={top} x2={x} y2={axisY} stroke="var(--ifm-color-emphasis-200, #ebeae5)" />
              <text
                x={x}
                y={axisY + 17}
                textAnchor="middle"
                fill="var(--ifm-font-color-secondary, #52514e)"
                fontSize="11"
              >
                {formatValue(tick)}
              </text>
            </g>
          );
        })}
        <line x1={left} y1={axisY} x2={width - right} y2={axisY} stroke="var(--ifm-color-emphasis-500, #b9b8b2)" />
        {rows.map((row) => (
          <g key={row.label}>
            <text x={left - 14} y={row.y - 3} textAnchor="end" fill={row.color} fontSize="13" fontWeight="600">
              {row.label}
            </text>
            {row.mean !== null && (
              <>
                <text x={left - 14} y={row.y + 13} textAnchor="end" fill="var(--ifm-font-color-secondary, #52514e)" fontSize="11">
                  moyenne {formatValue(row.mean)}{unit}
                </text>
                <line
                  x1={left + (row.mean / xMax) * plotWidth}
                  y1={row.y - 18}
                  x2={left + (row.mean / xMax) * plotWidth}
                  y2={row.y + 18}
                  stroke={row.color}
                  strokeWidth="2"
                  opacity="0.7"
                />
              </>
            )}
            {row.points.map((point, index) => {
              const jitter = row.points.length < 2 ? 0 : -14 + (index * 28) / (row.points.length - 1);
              const x = left + (point.value / xMax) * plotWidth;
              const y = row.y + jitter;
              const tooltip = `${row.label}, ${point.label} : ${formatValue(point.value)}${unit}`;
              return (
                <circle key={`${point.label}-${index}`} cx={x} cy={y} r="5" fill={row.color} opacity="0.85">
                  <title>{tooltip}</title>
                </circle>
              );
            })}
          </g>
        ))}
        <text
          x={width - right}
          y={height - 1}
          textAnchor="end"
          fill="var(--ifm-font-color-secondary, #52514e)"
          fontSize="11"
        >
          {xLabel}
        </text>
      </svg>
    </figure>
  );
}
