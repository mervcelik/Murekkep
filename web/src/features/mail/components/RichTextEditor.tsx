import { useState } from 'react'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import Dialog from '@mui/material/Dialog'
import DialogActions from '@mui/material/DialogActions'
import DialogContent from '@mui/material/DialogContent'
import DialogTitle from '@mui/material/DialogTitle'
import Divider from '@mui/material/Divider'
import FormHelperText from '@mui/material/FormHelperText'
import IconButton from '@mui/material/IconButton'
import Menu from '@mui/material/Menu'
import MenuItem from '@mui/material/MenuItem'
import TextField from '@mui/material/TextField'
import Tooltip from '@mui/material/Tooltip'
import Typography from '@mui/material/Typography'
import DataObjectOutlined from '@mui/icons-material/DataObjectOutlined'
import FormatBold from '@mui/icons-material/FormatBold'
import FormatItalic from '@mui/icons-material/FormatItalic'
import FormatListBulleted from '@mui/icons-material/FormatListBulleted'
import FormatListNumbered from '@mui/icons-material/FormatListNumbered'
import FormatUnderlined from '@mui/icons-material/FormatUnderlined'
import LinkOffOutlined from '@mui/icons-material/LinkOffOutlined'
import LinkOutlined from '@mui/icons-material/LinkOutlined'
import { EditorContent, useEditor, useEditorState, type Editor } from '@tiptap/react'
import StarterKit from '@tiptap/starter-kit'
import { placeholderLabel, placeholderToken } from '../render'

interface RichTextEditorProps {
  label: string
  /** Başlangıç HTML'i. Dışarıdan değiştirmek için bileşen `key` ile yeniden kurulur. */
  initialValue: string
  onChange: (html: string) => void
  placeholders: readonly string[]
  error?: string
  helperText?: string
  minHeight?: number
}

/**
 * Mail metni ve imza için zengin metin düzenleyici (K-078, TipTap): kalın, italik, altı çizili, liste, bağlantı ve
 * yer tutucu ekleme. Çıktı HTML'dir; sunucu kaydederken temizler.
 */
export function RichTextEditor({
  label,
  initialValue,
  onChange,
  placeholders,
  error,
  helperText,
  minHeight = 160,
}: RichTextEditorProps) {
  const editor = useEditor({
    extensions: [
      StarterKit.configure({
        heading: false,
        codeBlock: false,
        code: false,
        horizontalRule: false,
        link: { openOnClick: false, protocols: ['mailto'], defaultProtocol: 'https' },
      }),
    ],
    content: initialValue,
    editorProps: {
      attributes: { 'aria-label': label, role: 'textbox', 'aria-multiline': 'true' },
    },
    onUpdate: ({ editor: e }) => onChange(e.getHTML()),
  })

  return (
    <Box>
      <Typography component="label" variant="body2" color={error ? 'error' : 'text.secondary'}>
        {label}
      </Typography>
      <Box
        sx={{
          mt: 0.5,
          border: 1,
          borderColor: error ? 'error.main' : 'divider',
          borderRadius: 1,
          '&:focus-within': { borderColor: error ? 'error.main' : 'primary.main' },
        }}
      >
        {editor && <Toolbar editor={editor} label={label} placeholders={placeholders} />}
        <Divider />
        <Box
          sx={{
            px: 1.5,
            '& .tiptap': { minHeight, outline: 'none', py: 1 },
            '& .tiptap p': { my: 0.75 },
            '& .tiptap a': { color: 'primary.main' },
          }}
        >
          <EditorContent editor={editor} />
        </Box>
      </Box>
      {(error ?? helperText) && (
        <FormHelperText error={!!error}>{error ?? helperText}</FormHelperText>
      )}
    </Box>
  )
}

function Toolbar({
  editor,
  label,
  placeholders,
}: {
  editor: Editor
  label: string
  placeholders: readonly string[]
}) {
  const state = useEditorState({
    editor,
    selector: ({ editor: e }) => ({
      bold: e.isActive('bold'),
      italic: e.isActive('italic'),
      underline: e.isActive('underline'),
      bullet: e.isActive('bulletList'),
      ordered: e.isActive('orderedList'),
      link: e.isActive('link'),
    }),
  })
  const [menu, setMenu] = useState<HTMLElement | null>(null)
  const [linkOpen, setLinkOpen] = useState(false)
  const [url, setUrl] = useState('')

  const tool = (title: string, active: boolean, icon: React.ReactNode, run: () => void) => (
    <Tooltip title={title}>
      <IconButton
        size="small"
        aria-label={title}
        aria-pressed={active}
        color={active ? 'primary' : 'default'}
        onMouseDown={(e) => e.preventDefault()}
        onClick={run}
      >
        {icon}
      </IconButton>
    </Tooltip>
  )

  return (
    <Box
      role="toolbar"
      aria-label={`${label} biçim araçları`}
      sx={{ display: 'flex', flexWrap: 'wrap', alignItems: 'center', gap: 0.25, p: 0.5 }}
    >
      {tool('Kalın', state.bold, <FormatBold fontSize="small" />, () =>
        editor.chain().focus().toggleBold().run(),
      )}
      {tool('İtalik', state.italic, <FormatItalic fontSize="small" />, () =>
        editor.chain().focus().toggleItalic().run(),
      )}
      {tool('Altı çizili', state.underline, <FormatUnderlined fontSize="small" />, () =>
        editor.chain().focus().toggleUnderline().run(),
      )}
      {tool('Madde listesi', state.bullet, <FormatListBulleted fontSize="small" />, () =>
        editor.chain().focus().toggleBulletList().run(),
      )}
      {tool('Numaralı liste', state.ordered, <FormatListNumbered fontSize="small" />, () =>
        editor.chain().focus().toggleOrderedList().run(),
      )}
      {state.link
        ? tool('Bağlantıyı kaldır', true, <LinkOffOutlined fontSize="small" />, () =>
            editor.chain().focus().unsetLink().run(),
          )
        : tool('Bağlantı ekle', false, <LinkOutlined fontSize="small" />, () => {
            setUrl('https://')
            setLinkOpen(true)
          })}
      <Box sx={{ flex: 1 }} />
      <Button
        size="small"
        startIcon={<DataObjectOutlined />}
        aria-haspopup="menu"
        onMouseDown={(e) => e.preventDefault()}
        onClick={(e) => setMenu(e.currentTarget)}
      >
        Yer tutucu ekle
      </Button>
      <Menu anchorEl={menu} open={menu !== null} onClose={() => setMenu(null)}>
        {placeholders.map((p) => (
          <MenuItem
            key={p}
            onClick={() => {
              editor.chain().focus().insertContent(placeholderToken(p)).run()
              setMenu(null)
            }}
          >
            {placeholderLabel(p)}
            <Typography component="span" variant="caption" color="text.secondary" sx={{ ml: 1 }}>
              {placeholderToken(p)}
            </Typography>
          </MenuItem>
        ))}
      </Menu>

      <Dialog open={linkOpen} onClose={() => setLinkOpen(false)} maxWidth="xs" fullWidth>
        <DialogTitle>Bağlantı ekle</DialogTitle>
        <DialogContent>
          <TextField
            autoFocus
            label="Adres"
            value={url}
            onChange={(e) => setUrl(e.target.value)}
            helperText="Önce bağlantı yapılacak metni seçin."
            sx={{ mt: 1 }}
          />
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setLinkOpen(false)}>Vazgeç</Button>
          <Button
            variant="contained"
            disabled={!/^(https?:\/\/|mailto:)\S+/.test(url)}
            onClick={() => {
              editor.chain().focus().extendMarkRange('link').setLink({ href: url }).run()
              setLinkOpen(false)
            }}
          >
            Ekle
          </Button>
        </DialogActions>
      </Dialog>
    </Box>
  )
}
