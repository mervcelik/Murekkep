import { screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it, vi } from 'vitest'
import type { ApiError } from '@/shared/api/errors'
import { renderWithProviders } from '@/test/render'
import { TransactionForm } from '../components/TransactionForm'
import { emptyTransaction } from '../schema'
import type { ManualTransactionType } from '../types'

const cari = { id: 'c1', title: 'Deniz Gıda Ltd.' }

function renderForm(type: ManualTransactionType = 'Collection', error?: ApiError) {
  const onSubmit = vi.fn()
  const view = renderWithProviders(
    <TransactionForm
      defaultValues={{ ...emptyTransaction(type, cari.id), date: '2026-12-05' }}
      fixedCari={cari}
      submitLabel="Kaydet"
      error={error}
      onSubmit={onSubmit}
    />,
  )
  return { onSubmit, ...view }
}

const save = () => userEvent.click(screen.getByRole('button', { name: 'Kaydet' }))

describe('Hareket formu', () => {
  it('tahsilatta tutar zorunlu; ödeme şekli varsayılan nakit, yön Alacak', async () => {
    const { onSubmit } = renderForm('Collection')
    expect(screen.getByText('Deniz Gıda Ltd.')).toBeInTheDocument()
    expect(screen.getByText(/Alacak yazılır/)).toBeInTheDocument()
    expect(screen.getByLabelText(/Ödeme şekli/)).toHaveValue('Cash')
    expect(screen.queryByLabelText(/Çek no/)).not.toBeInTheDocument()

    await save()
    expect(await screen.findByText('Tutar sıfırdan büyük olmalı.')).toBeInTheDocument()

    await userEvent.type(screen.getByLabelText(/Tutar/), '1.5,555')
    await save()
    expect(await screen.findByText('Tutar sıfırdan büyük olmalı.')).toBeInTheDocument()
    await userEvent.clear(screen.getByLabelText(/Tutar/))
    await userEvent.type(screen.getByLabelText(/Tutar/), '400,555')
    await save()
    expect(await screen.findByText('En fazla 2 ondalık.')).toBeInTheDocument()
    expect(onSubmit).not.toHaveBeenCalled()
  })

  it('geçerli tahsilatı gönderir; boş alanlar null, çek bilgisi gitmez', async () => {
    const { onSubmit } = renderForm('Collection')
    await userEvent.type(screen.getByLabelText(/Tutar/), '400,50')
    await userEvent.selectOptions(screen.getByLabelText(/Ödeme şekli/), 'BankTransfer')
    await userEvent.type(screen.getByLabelText('Belge no'), '  DK-1 ')
    await save()
    await waitFor(() => expect(onSubmit).toHaveBeenCalledTimes(1))
    expect(onSubmit.mock.calls[0]![0]).toEqual({
      cariId: 'c1',
      type: 'Collection',
      date: '2026-12-05',
      dueDate: null,
      documentNo: 'DK-1',
      description: null,
      amount: 400.5,
      paymentMethod: 'BankTransfer',
      instrument: null,
    })
  })

  it('alınan çekte no, banka ve vade zorunlu; keşideci gönderilir, ödeme şekli gitmez', async () => {
    const { onSubmit } = renderForm('Collection')
    await userEvent.selectOptions(screen.getByLabelText(/Hareket türü/), 'ReceivedCheque')
    expect(screen.queryByLabelText(/Ödeme şekli/)).not.toBeInTheDocument()
    await userEvent.type(screen.getByLabelText(/Tutar/), '300')
    await save()
    expect(await screen.findByText('Çek numarası boş olamaz.')).toBeInTheDocument()
    expect(screen.getByText('Banka adı boş olamaz.')).toBeInTheDocument()
    expect(screen.getByText('Vade tarihi boş olamaz.')).toBeInTheDocument()

    await userEvent.type(screen.getByLabelText(/Çek no/), 'CEK-001')
    await userEvent.type(screen.getByLabelText(/Banka/), 'Ziraat Bankası')
    await userEvent.type(screen.getByLabelText('Keşideci'), 'Ali Veli')
    await userEvent.type(screen.getByLabelText(/Vade tarihi/), '2026-12-01')
    await save()
    expect(
      await screen.findByText('Vade tarihi hareket tarihinden önce olamaz.'),
    ).toBeInTheDocument()

    await userEvent.clear(screen.getByLabelText(/Vade tarihi/))
    await userEvent.type(screen.getByLabelText(/Vade tarihi/), '2027-02-28')
    await save()
    await waitFor(() => expect(onSubmit).toHaveBeenCalledTimes(1))
    expect(onSubmit.mock.calls[0]![0]).toMatchObject({
      type: 'ReceivedCheque',
      amount: 300,
      dueDate: '2027-02-28',
      paymentMethod: null,
      instrument: {
        number: 'CEK-001',
        bankName: 'Ziraat Bankası',
        branchName: null,
        partyName: 'Ali Veli',
      },
    })
  })

  it('verilen senette banka ve borçlu alanı yoktur; dekontta yön Borç', async () => {
    renderForm('IssuedNote')
    expect(screen.getByLabelText(/Senet no/)).toBeInTheDocument()
    expect(screen.queryByLabelText(/Banka/)).not.toBeInTheDocument()
    expect(screen.queryByLabelText('Borçlu')).not.toBeInTheDocument()
    expect(screen.getByText(/Borç yazılır/)).toBeInTheDocument()

    await userEvent.selectOptions(screen.getByLabelText(/Hareket türü/), 'ReceivedNote')
    expect(screen.getByLabelText('Borçlu')).toBeInTheDocument()
    expect(screen.getByText(/Alacak yazılır/)).toBeInTheDocument()
  })

  it('sunucunun alan hatasını (instrument.bankName) ilgili alanda gösterir', async () => {
    const error = {
      status: 400,
      data: {
        title: 'Bir veya daha fazla alan geçersiz.',
        status: 400,
        errorCode: 'VALIDATION_FAILED',
        errors: { 'instrument.bankName': ['Banka adı çok uzun.'] },
      },
    } as ApiError
    renderForm('IssuedCheque', error)
    expect(await screen.findByText('Banka adı çok uzun.')).toBeInTheDocument()
  })
})
