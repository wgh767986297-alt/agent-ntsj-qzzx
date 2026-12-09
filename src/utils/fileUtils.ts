import codeIcon from '@/assets/icons/files/icon-file-code.png'
import configIcon from '@/assets/icons/files/icon-file-config.png'
import defaultIcon from '@/assets/icons/files/icon-file-default.png'
import excelIcon from '@/assets/icons/files/icon-file-excel.png'
import htmlIcon from '@/assets/icons/files/icon-file-html.png'
import imageIcon from '@/assets/icons/files/icon-file-img.png'
import pdfIcon from '@/assets/icons/files/icon-file-pdf.png'
import pptIcon from '@/assets/icons/files/icon-file-ppt.png'
import textIcon from '@/assets/icons/files/icon-file-txt.png'
import wordIcon from '@/assets/icons/files/icon-file-word.png'

const iconMap: Record<string, string> = {
  '.pdf': pdfIcon,
  '.doc': wordIcon,
  '.docx': wordIcon,
  '.xls': excelIcon,
  '.xlsx': excelIcon,
  '.csv': excelIcon,
  '.ppt': pptIcon,
  '.pptx': pptIcon,
  '.txt': textIcon,
  '.md': textIcon,
  '.markdown': textIcon,
  '.html': htmlIcon,
  '.htm': htmlIcon,
  '.xhtml': htmlIcon,
  '.json': configIcon,
  '.yaml': configIcon,
  '.yml': configIcon,
  '.toml': configIcon,
  '.ini': configIcon,
  '.env': configIcon,
  '.conf': configIcon,
  '.config': configIcon,
  '.properties': configIcon,
  '.xml': configIcon,
  '.js': codeIcon,
  '.jsx': codeIcon,
  '.ts': codeIcon,
  '.tsx': codeIcon,
  '.vue': codeIcon,
  '.css': codeIcon,
  '.scss': codeIcon,
  '.less': codeIcon,
  '.py': codeIcon,
  '.java': codeIcon,
  '.c': codeIcon,
  '.cpp': codeIcon,
  '.h': codeIcon,
  '.hpp': codeIcon,
  '.cs': codeIcon,
  '.go': codeIcon,
  '.rs': codeIcon,
  '.php': codeIcon,
  '.rb': codeIcon,
  '.swift': codeIcon,
  '.kt': codeIcon,
  '.kts': codeIcon,
  '.dart': codeIcon,
  '.sh': codeIcon,
  '.bat': codeIcon,
  '.ps1': codeIcon,
  '.png': imageIcon,
  '.jpg': imageIcon,
  '.jpeg': imageIcon,
  '.gif': imageIcon,
  '.webp': imageIcon,
  '.svg': imageIcon,
  '.bmp': imageIcon,
}

/** 根据文件扩展名返回由 Vite 构建并带哈希的图标地址。 */
export function getFileIcon(filename: string): string {
  const extension = filename.toLowerCase().substring(filename.lastIndexOf('.'))
  return iconMap[extension] || defaultIcon
}
