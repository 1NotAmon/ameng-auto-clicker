# STYLE.md

# Windows 11 Fluent Design System

本文件定義整個應用程式的 UI 視覺規範。

所有介面、元件、視窗及互動效果都必須遵循本設計系統。

---

## 1. Design Direction

採用 Windows 11 原生 Fluent Design 作為核心設計語言。

設計關鍵字：

- Native Windows Experience

- Fluent Design

- Clean & Minimal

- Modern Desktop UI

- Consistent Layout

- Subtle Interaction

參考方向：

- Windows 11 Settings

- Microsoft Store

- Windows Security

- Windows 11 System Dialogs

不要自行混入 macOS、Material Design 或網頁 Dashboard 的視覺風格。

## 2. Color Palette

### Light Theme

| Token             | Value   |
| ----------------- | ------- |
| Background        | #F3F3F3 |
| Surface           | #FFFFFF |
| Surface Secondary | #F9F9F9 |
| Surface Tertiary  | #F0F0F0 |
| Accent            | #0067C0 |
| Accent Hover      | #1975C9 |
| Accent Pressed    | #005A9E |
| Text Primary      | #1A1A1A |
| Text Secondary    | #606060 |
| Text Disabled     | #A0A0A0 |
| Border            | #E5E5E5 |
| Divider           | #E6E6E6 |

### Dark Theme

| Token             | Value   |
| ----------------- | ------- |
| Background        | #202020 |
| Surface           | #2B2B2B |
| Surface Secondary | #323232 |
| Surface Tertiary  | #383838 |
| Accent            | #60CDFF |
| Accent Hover      | #80D8FF |
| Accent Pressed    | #40B8EA |
| Text Primary      | #FFFFFF |
| Text Secondary    | #BDBDBD |
| Text Disabled     | #707070 |
| Border            | #404040 |
| Divider           | #3D3D3D |

所有顏色必須透過統一的 Theme Resources 管理，不要在個別元件中任意指定顏色。

## 3. Typography

主要字體：

- Segoe UI Variable

- Segoe UI

字體層級：

| Element       | Size | Weight   |
| ------------- | ---- | -------- |
| Page Title    | 24px | SemiBold |
| Section Title | 18px | SemiBold |
| Card Title    | 15px | SemiBold |
| Body          | 14px | Normal   |
| Secondary     | 12px | Normal   |
| Button        | 14px | SemiBold |
| Caption       | 11px | Normal   |

排版要求：

- 保持清楚的視覺層級。

- 避免過多粗體。

- 避免過小的文字。

- 保持一致的行高。

- 不使用裝飾性字體。

## 4. Corner Radius

採用 Windows 11 柔和圓角。

| Component       | Radius |
| --------------- | ------ |
| Main Window     | 8px    |
| Card            | 8px    |
| Button          | 4px    |
| Input           | 4px    |
| Dialog          | 8px    |
| Tooltip         | 4px    |
| Small Container | 6px    |

不要把所有元件都設計成大型膠囊。

## 5. Spacing System

使用 4px 為基礎的間距系統。

| Token   | Value |
| ------- | ----- |
| XS      | 4px   |
| SM      | 8px   |
| MD      | 12px  |
| LG      | 16px  |
| XL      | 20px  |
| XXL     | 24px  |
| Section | 32px  |

所有元件必須保持一致的間距與對齊。

## 6. Surface & Elevation

介面使用明確的背景層級。

- Background：主要視窗背景。

- Surface：主要內容區域。

- Surface Secondary：次要內容區域。

- Surface Tertiary：互動或懸停區域。

陰影要求：

- 使用低透明度陰影。

- 避免明顯的漂浮效果。

- 優先使用細緻邊框區分區域。

- 不使用過度強烈的外發光。

## 7. Component Design

### Buttons

Primary Button：

- 使用 Accent 背景。

- 使用清楚的文字對比。

- Hover 時稍微改變亮度。

- Pressed 時呈現按壓狀態。

Secondary Button：

- 使用 Surface Secondary 背景。

- 使用細緻邊框。

- 不搶主要操作按鈕的視覺焦點。

Text Button：

- 無明顯背景。

- Hover 時顯示淡色背景。

### Input Fields

- 使用簡潔的矩形輸入框。

- 使用細緻邊框。

- Focus 時顯示 Accent 邊框。

- Placeholder 使用 Secondary Text。

- 保持足夠的輸入高度。

### Cards

- 使用統一 Surface 顏色。

- 保持適當內距。

- 使用細緻邊框。

- 不使用過度明顯的陰影。

### Toggle Switch

- 使用 Windows 11 原生開關視覺。

- 開啟狀態使用 Accent。

- 關閉狀態使用中性灰色。

- 切換動畫保持短暫自然。

### Segmented Control

- 使用統一的選項容器。

- 選取項目具有清楚的背景區別。

- 避免過度裝飾。

### Tooltips

- 使用簡潔的深色或淺色背景。

- 使用小型圓角。

- 文字保持清楚易讀。

## 8. Iconography

主要圖示來源：

Fluent UI System Icons

規範：

- 統一使用 Fluent 圖示。

- 常用尺寸為 16px、20px、24px。

- 圖示線條與視覺重量保持一致。

- 不混用不同風格的圖示。

- 不使用 Emoji 代替正式 UI 圖示。

## 9. Window Design

- 保持 Windows 11 原生視窗體驗。

- 標題列與內容區域視覺一致。

- 使用簡潔的視窗控制按鈕。

- 支援 Light / Dark Theme。

- 視窗邊框保持細緻。

- 不使用過時的 Windows 7 視窗風格。

## 10. Animation & Interaction

動畫必須自然、輕量且不影響操作。

| Interaction      | Duration |
| ---------------- | -------- |
| Hover            | 120ms    |
| Button Press     | 80ms     |
| Toggle           | 160ms    |
| Page Transition  | 200ms    |
| Dialog           | 200ms    |
| Window Transition| 220ms    |

規範：

- 使用簡單的透明度與顏色過渡。

- 避免誇張的縮放動畫。

- 避免大量持續運行的動畫。

- 不影響低效能裝置的使用體驗。

## 11. Dark Mode

Dark Theme 必須是完整設計，不是單純反轉顏色。

要求：

- 正確區分不同 Surface 層級。

- 保持文字對比度。

- 邊框不可過亮。

- Accent 顏色需要適合深色背景。

- 所有元件都必須支援深色模式。

## 12. Responsive Layout

- 支援不同視窗尺寸。

- 保持內容比例合理。

- 避免固定尺寸造成內容裁切。

- 視窗縮小時優先調整間距。

- 不允許元件互相重疊。

## 13. Forbidden Styles

禁止使用：

- Windows XP / Windows 7 舊式控制項風格。

- 過度誇張的玻璃擬態。

- 大面積模糊背景。

- 強烈霓虹發光。

- 過多漸層。

- 大型膠囊式按鈕。

- 過度圓潤的卡通風格。

- 不一致的圖示來源。

- 隨意使用的裝飾性動畫。

- 網頁式 Dashboard 視覺。

## 14. Final Design Principle

最終成品應該像一款真正的 Windows 11 原生應用程式。

不要只追求漂亮，更重要的是：

- 一致性

- 可讀性

- 易用性

- 原生感

- 效能

- 細節品質

每個元件都必須遵循同一套設計語言。

**Design Goal: Windows 11 Native Fluent Experience.**
