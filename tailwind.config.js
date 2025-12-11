// tailwind.config.js
/** @type {import('tailwindcss').Config} */
module.exports = {
  // 將 content 留空 (避免掃描)，這是對的。
  content: [], 
  theme: {
    extend: {},
  },
  plugins: [],
  
  // 💡 關鍵變動：使用 safelist 告訴 Tailwind 生成所有可能的類別
  safelist: [
    // 範例：生成所有 text-顏色-數字 的類別
    {
      pattern: /text-(sky|red|green|blue|gray)-(100|200|300|400|500|600|700|800|900)/,
      variants: ['hover', 'focus'], // 可選：也生成 hover: 和 focus: 變體
    },
    // 🏆 最佳做法：使用一個大型但受控的列表
    // 由於生成所有可能的組合會導致數百 MB 的 CSS，最好的方法是使用一個預先定義的列表或一個更保守的正規表達式。

    // 我們將使用一個更實際的通配符，它會生成大量但不會是天文數字的 CSS
    // 範例：font-bold
    {
      pattern: /(font|bg|text|border|w|h|max-w|min-h)-(.*)/,
      // 這個正規表達式涵蓋了大部分核心類別 (背景、文字、邊界、間距、寬高)
      variants: ['sm', 'md', 'lg'], // 這裡也包含響應式前綴
    },
    // 支援不需要響應式變體的類別
    {
      pattern: /^(cursor|overflow|display|position|flex|justify|items|z|shadow|selector|rotate|shrink)-(.*)/,
    },
    // 支援 p,m 間距
    {
      pattern: /(p|m)(t|m|b|l|r|x|y)?-(.*)/,
      variants: ['sm', 'md', 'lg'], // 這裡也包含響應式前綴
    },
    // 手動添加一些重要的類別 (如果它們沒有被上面的模式涵蓋)
    'flex',
    'relative',
    'absolute',
    'block',
    'hidden',
    'grid',
    // ... 可以根據需要繼續添加
  ]
}