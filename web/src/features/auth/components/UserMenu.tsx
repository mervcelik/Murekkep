import { useState } from 'react'
import Button from '@mui/material/Button'
import Divider from '@mui/material/Divider'
import ListItemIcon from '@mui/material/ListItemIcon'
import Menu from '@mui/material/Menu'
import MenuItem from '@mui/material/MenuItem'
import Typography from '@mui/material/Typography'
import AccountCircleOutlined from '@mui/icons-material/AccountCircleOutlined'
import KeyOutlined from '@mui/icons-material/KeyOutlined'
import LogoutOutlined from '@mui/icons-material/LogoutOutlined'
import { useNavigate } from 'react-router'
import { useAppSelector } from '@/app/hooks'
import { selectCurrentUser } from '@/shared/auth/slice'
import { useLogoutMutation } from '../api'
import { CHANGE_PASSWORD_PATH } from '../homePath'

/** Üst bardaki kullanıcı menüsü: ad, şirket, şifre değiştir, çıkış. */
export function UserMenu() {
  const user = useAppSelector(selectCurrentUser)
  const [anchor, setAnchor] = useState<HTMLElement | null>(null)
  const navigate = useNavigate()
  const [logout] = useLogoutMutation()

  if (!user) return null

  const close = () => setAnchor(null)

  return (
    <>
      <Button
        color="inherit"
        onClick={(e) => setAnchor(e.currentTarget)}
        startIcon={<AccountCircleOutlined />}
        aria-label="Kullanıcı menüsü"
        sx={{ textTransform: 'none', maxWidth: { xs: 56, sm: 260 }, minWidth: 0 }}
      >
        <Typography noWrap component="span" sx={{ display: { xs: 'none', sm: 'inline' } }}>
          {user.fullName}
        </Typography>
      </Button>
      <Menu anchorEl={anchor} open={!!anchor} onClose={close}>
        <MenuItem disabled sx={{ display: 'block', opacity: '1 !important' }}>
          <Typography variant="subtitle2">{user.fullName}</Typography>
          <Typography variant="body2" color="text.secondary">
            {user.company?.title ?? 'Sistem yöneticisi'}
          </Typography>
        </MenuItem>
        <Divider />
        <MenuItem
          onClick={() => {
            close()
            void navigate(CHANGE_PASSWORD_PATH)
          }}
        >
          <ListItemIcon>
            <KeyOutlined fontSize="small" />
          </ListItemIcon>
          Şifre değiştir
        </MenuItem>
        <MenuItem
          onClick={() => {
            close()
            void logout().then(() => navigate('/giris', { replace: true }))
          }}
        >
          <ListItemIcon>
            <LogoutOutlined fontSize="small" />
          </ListItemIcon>
          Çıkış yap
        </MenuItem>
      </Menu>
    </>
  )
}
